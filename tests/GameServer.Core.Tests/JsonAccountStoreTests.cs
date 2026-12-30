using GameServer.Core.Accounts;
using GameServer.Core.Saves;
using GameServer.Storage;

namespace GameServer.Core.Tests;

// data/accounts.json holds every account and character: an unreadable file must stop Auth, never start it empty.
public class JsonAccountStoreTests : IDisposable
{
    readonly string _path = Path.Combine(Path.GetTempPath(), $"accounts-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        foreach (var f in new[] { _path, _path + ".bak", _path + ".tmp" })
            if (File.Exists(f)) File.Delete(f);
    }

    static Account NewAccount(string name) => new(Guid.NewGuid(), name, "hash", "salt", DateTimeOffset.UtcNow);

    [Theory]
    [InlineData("{ not json")]
    public void An_unreadable_account_store_is_refused_and_left_as_it_is(string content)
    {
        File.WriteAllText(_path, content);

        Assert.Throws<UnreadableSaveException>(() => new JsonAccountStore(_path));
        Assert.Equal(content, File.ReadAllText(_path));
    }

    [Fact]
    public void A_change_while_the_account_store_is_briefly_held_is_saved()
    {
        new JsonAccountStore(_path).AddAccount(NewAccount("first"));
        var store = new JsonAccountStore(_path);

        // A reader that doesn't share delete, like an antivirus scan: replacing the file is refused while it reads.
        using (FileHold.For(_path, FileShare.ReadWrite, 300))
            store.AddAccount(NewAccount("second"));

        var reloaded = new JsonAccountStore(_path);
        Assert.NotNull(reloaded.FindAccount("first"));
        Assert.NotNull(reloaded.FindAccount("second"));
    }

    [Fact]
    public void A_missing_and_an_empty_account_store_start_and_a_blank_or_null_one_is_refused()
    {
        foreach (string? content in new[] { null, "{\"Accounts\":[],\"Characters\":[]}" })
        {
            File.Delete(_path);
            if (content is not null) File.WriteAllText(_path, content);
            new JsonAccountStore(_path).AddAccount(NewAccount("first"));
            Assert.NotNull(new JsonAccountStore(_path).FindAccount("first"));
        }
        foreach (string content in new[] { "", "null" })
        {
            File.WriteAllText(_path, content);
            Assert.Contains("left as it is", Assert.Throws<UnreadableSaveException>(() => new JsonAccountStore(_path)).Message);
            Assert.Equal(content, File.ReadAllText(_path));
        }
    }

    [Fact]
    public void A_change_that_could_not_be_written_does_not_come_back_with_the_next_save()
    {
        // Its folder is gone during the write: that fails on every system, a file held open only on Windows.
        string folder = _path + ".folder", path = Path.Combine(folder, "accounts.json");
        Directory.CreateDirectory(folder);
        try
        {
            var account = NewAccount("first");
            var store = new JsonAccountStore(path);
            store.AddAccount(account);
            Directory.Move(folder, folder + ".away");
            Assert.ThrowsAny<IOException>(() => store.UpdateAccount(account with { PasswordHash = "rejected" }));
            Directory.Move(folder + ".away", folder);
            Assert.Equal("hash", new JsonAccountStore(path).FindAccount("first")!.PasswordHash);
            store.AddAccount(NewAccount("second"));
            Assert.Equal("hash", new JsonAccountStore(path).FindAccount("first")!.PasswordHash);
            Assert.Equal("hash", store.FindAccount("first")!.PasswordHash);
        }
        finally
        {
            foreach (string left in new[] { folder, folder + ".away" }) if (Directory.Exists(left)) Directory.Delete(left, recursive: true);
        }
    }

    static SavedItem MainItem(byte x, byte y, uint hash, int stack = 1) =>
        new(AccountService.MainInventoryId, x, y, hash, stack);

    static void AssertEveryItemExistsOnce(AccountService svc, string first, string second, params uint[] expectedHashes)
    {
        var all = (svc.FindCharacter(first)!.Items ?? [])
            .Concat(svc.FindCharacter(second)!.Items ?? [])
            .Select(i => i.TypeHash)
            .Order()
            .ToArray();
        Assert.Equal(expectedHashes.Order().ToArray(), all);
    }

    [Fact]
    public void ExchangeItems_swaps_offers_atomically_and_refuses_duplicate_or_missing_items()
    {
        var store = new JsonAccountStore(_path);
        var svc = new AccountService(store);
        var a = svc.Register("alice_acc", "pass1234").Value!;
        var b = svc.Register("bob_acc", "pass1234").Value!;
        svc.CreateCharacter(a.Id, "Alice", CharacterClass.Warrior);
        svc.CreateCharacter(b.Id, "Bob", CharacterClass.Witch);

        var aItem1 = MainItem(0, 0, 1001);
        var aItem2 = MainItem(1, 0, 1002);
        var bItem1 = MainItem(0, 0, 2001);
        var bItem2 = MainItem(1, 0, 2002);
        svc.SetItems("Alice", [aItem1, aItem2]);
        svc.SetItems("Bob", [bItem1, bItem2]);

        // Missing item is refused and changes neither character.
        var missing = svc.ExchangeItems("trade-missing", "Alice", [MainItem(0, 0, 9999)], "Bob", [bItem1]);
        Assert.False(missing.Ok);
        Assert.Equal(TradeError.ItemMissing, missing.Error);
        AssertEveryItemExistsOnce(svc, "Alice", "Bob", 1001, 1002, 2001, 2002);

        // Offering the same item twice when Alice only has one is refused.
        var dupOffer = svc.ExchangeItems("trade-dup-offer", "Alice", [aItem1, aItem1], "Bob", [bItem1]);
        Assert.False(dupOffer.Ok);
        Assert.Equal(TradeError.ItemMissing, dupOffer.Error);
        AssertEveryItemExistsOnce(svc, "Alice", "Bob", 1001, 1002, 2001, 2002);

        // Valid swap moves aItem1 -> Bob and bItem1 -> Alice in one saved step.
        var ok = svc.ExchangeItems("trade-1", "Alice", [aItem1], "Bob", [bItem1]);
        Assert.True(ok.Ok);
        AssertEveryItemExistsOnce(svc, "Alice", "Bob", 1001, 1002, 2001, 2002);
        Assert.Contains(svc.FindCharacter("Alice")!.Items!, i => i.TypeHash == 2001);
        Assert.DoesNotContain(svc.FindCharacter("Alice")!.Items!, i => i.TypeHash == 1001);
        Assert.Contains(svc.FindCharacter("Bob")!.Items!, i => i.TypeHash == 1001);
        Assert.DoesNotContain(svc.FindCharacter("Bob")!.Items!, i => i.TypeHash == 2001);

        // Reload from disk confirms both sides persisted together.
        var reloaded = new AccountService(new JsonAccountStore(_path));
        AssertEveryItemExistsOnce(reloaded, "Alice", "Bob", 1001, 1002, 2001, 2002);

        // Repeated request with the same requestId is refused and changes nothing.
        var repeat = svc.ExchangeItems("trade-1", "Alice", [aItem2], "Bob", [bItem2]);
        Assert.False(repeat.Ok);
        Assert.Equal(TradeError.DuplicateRequest, repeat.Error);
        AssertEveryItemExistsOnce(svc, "Alice", "Bob", 1001, 1002, 2001, 2002);
        Assert.Contains(svc.FindCharacter("Alice")!.Items!, i => i.TypeHash == 1002);
        Assert.Contains(svc.FindCharacter("Bob")!.Items!, i => i.TypeHash == 2002);
    }

    [Fact]
    public void ExchangeItems_refuses_when_either_backpack_is_full_and_preserves_every_item_once()
    {
        var store = new JsonAccountStore(_path);
        var svc = new AccountService(store);
        var a = svc.Register("full_a", "pass1234").Value!;
        var b = svc.Register("full_b", "pass1234").Value!;
        svc.CreateCharacter(a.Id, "FullAlice", CharacterClass.Warrior);
        svc.CreateCharacter(b.Id, "FullBob", CharacterClass.Witch);

        // Use a small 2x1 backpack: Alice has 2 items (full), Bob has 2 items (full).
        var a0 = MainItem(0, 0, 3001);
        var a1 = MainItem(1, 0, 3002);
        var b0 = MainItem(0, 0, 4001);
        var b1 = MainItem(1, 0, 4002);
        svc.SetItems("FullAlice", [a0, a1]);
        svc.SetItems("FullBob", [b0, b1]);

        // Alice gives 0 items, Bob gives 1 -> Alice's backpack is full.
        var aFull = svc.ExchangeItems("full-1", "FullAlice", [], "FullBob", [b0], backpackWidth: 2, backpackHeight: 1);
        Assert.False(aFull.Ok);
        Assert.Equal(TradeError.BackpackFull, aFull.Error);
        AssertEveryItemExistsOnce(svc, "FullAlice", "FullBob", 3001, 3002, 4001, 4002);

        // Alice gives 1 item, Bob gives 0 -> Bob's backpack is full.
        var bFull = svc.ExchangeItems("full-2", "FullAlice", [a0], "FullBob", [], backpackWidth: 2, backpackHeight: 1);
        Assert.False(bFull.Ok);
        Assert.Equal(TradeError.BackpackFull, bFull.Error);
        AssertEveryItemExistsOnce(svc, "FullAlice", "FullBob", 3001, 3002, 4001, 4002);

        // Alice gives 1 item and Bob gives 1 item -> freed slot makes room for both!
        var fits = svc.ExchangeItems("full-3", "FullAlice", [a0], "FullBob", [b0], backpackWidth: 2, backpackHeight: 1);
        Assert.True(fits.Ok);
        AssertEveryItemExistsOnce(svc, "FullAlice", "FullBob", 3001, 3002, 4001, 4002);
    }

    [Fact]
    public void ExchangeItems_leaves_both_characters_unchanged_when_the_store_write_fails()
    {
        string folder = _path + ".trade-folder", path = Path.Combine(folder, "accounts.json");
        Directory.CreateDirectory(folder);
        try
        {
            var store = new JsonAccountStore(path);
            var svc = new AccountService(store);
            var a = svc.Register("io_a", "pass1234").Value!;
            var b = svc.Register("io_b", "pass1234").Value!;
            svc.CreateCharacter(a.Id, "WriteAlice", CharacterClass.Warrior);
            svc.CreateCharacter(b.Id, "WriteBob", CharacterClass.Witch);
            var aItem = MainItem(0, 0, 5001);
            var bItem = MainItem(0, 0, 6001);
            svc.SetItems("WriteAlice", [aItem]);
            svc.SetItems("WriteBob", [bItem]);

            Directory.Move(folder, folder + ".away");
            var failed = svc.ExchangeItems("trade-fail", "WriteAlice", [aItem], "WriteBob", [bItem]);
            Directory.Move(folder + ".away", folder);

            Assert.False(failed.Ok);
            Assert.Equal(TradeError.WriteFailed, failed.Error);
            AssertEveryItemExistsOnce(svc, "WriteAlice", "WriteBob", 5001, 6001);
            Assert.Contains(svc.FindCharacter("WriteAlice")!.Items!, i => i.TypeHash == 5001);
            Assert.Contains(svc.FindCharacter("WriteBob")!.Items!, i => i.TypeHash == 6001);

            var reloaded = new AccountService(new JsonAccountStore(path));
            AssertEveryItemExistsOnce(reloaded, "WriteAlice", "WriteBob", 5001, 6001);
            Assert.Contains(reloaded.FindCharacter("WriteAlice")!.Items!, i => i.TypeHash == 5001);
            Assert.Contains(reloaded.FindCharacter("WriteBob")!.Items!, i => i.TypeHash == 6001);
        }
        finally
        {
            foreach (string left in new[] { folder, folder + ".away" }) if (Directory.Exists(left)) Directory.Delete(left, recursive: true);
        }
    }
}
