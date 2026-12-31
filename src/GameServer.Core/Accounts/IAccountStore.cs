namespace GameServer.Core.Accounts;

public interface IAccountStore
{
    Account? FindAccount(string name);
    Account? GetAccount(Guid id);
    void AddAccount(Account account);
    void UpdateAccount(Account account);
    IReadOnlyList<Character> CharactersOf(Guid accountId);
    Character? FindCharacter(string name);
    Character? GetCharacter(Guid id);
    void AddCharacter(Character character);
    void UpdateCharacter(Character character);
    void DeleteCharacter(Guid id);

    /// <summary>A character and its account changed together (a PoE2 item between the inventory and the account's stash):
    /// a store with transactions saves both or neither. False, with nothing changed, when one of the two is no longer there.</summary>
    bool UpdateCharacterAndAccount(Character character, Account account)
    {
        if (GetCharacter(character.Id) is null || GetAccount(account.Id) is null) return false;
        UpdateCharacter(character);
        UpdateAccount(account);
        return true;
    }

    /// <summary>A character got a new name (<paramref name="renamed"/>, same id; PoE2's rename at character select): a
    /// store that keeps other saves under the name moves them to the new one in the same write. False, with nothing changed,
    /// when no character of that id has <paramref name="oldName"/> any more.</summary>
    bool RenameCharacter(Character renamed, string oldName)
    {
        if (!string.Equals(GetCharacter(renamed.Id)?.Name, oldName, StringComparison.OrdinalIgnoreCase)) return false;
        UpdateCharacter(renamed);
        return true;
    }
}
