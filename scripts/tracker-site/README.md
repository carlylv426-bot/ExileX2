# The tracker web site

<https://exilex2-tracker.exile2.workers.dev> shows the tasks and claims to the members of this repository. It is a Cloudflare Worker.

- **Who gets in:** visitors sign in with GitHub. Every request for data goes to GitHub with the visitor's own token, which reaches only
  what both the visitor and the GitHub App may read. Whoever is removed from the repository gets no more data. The app can only read.
- **What is stored:** the app's ID and secret in the Worker's store. A visitor's token is only in that visitor's own encrypted cookie, for 8 hours.
- **The page updates itself.** It reads `Agents/roadmap/tasks.json` on main and the open issues and pull requests at every visit.
- **Test:** `node --test scripts/tracker-site/site.test.mjs`
- **Publish a change of the page or its code** (the owner's Cloudflare account): `npx wrangler deploy -c scripts/tracker-site/wrangler.toml`
- **Set up from nothing:** publish, open `/setup` on the site as the repository's owner, create the app and install it on this repository only.
