# Aaranya office access

Deploy this folder as one full-stack project. Only public/ contains browser files. The two function adapters share server/verify.mjs. No database is necessary for one fixed game code.

## Vercel
1. Import the project and choose AaranyaAccess as the root directory if importing the full Unity repository.
2. Choose Other for the framework, leave the build command empty and use public as the output directory.
3. In project settings, create a sensitive environment variable named AARANYA_PIN for production. Use exactly four numeric digits, including any leading zeroes. Use a separate value if you enable previews.
4. Deploy. After changing a secret, redeploy. Open the HTTPS deployment URL and test the keypad.

## Netlify
1. Connect the repository. Set the base directory to AaranyaAccess if importing the full Unity repository. Use a Git-backed deploy so Netlify builds the function. Dragging public/ onto the site only uploads the UI.
2. Use the included netlify.toml. Leave the build command empty.
3. Set AARANYA_PIN in the site's environment variables with Functions access. Use four digits. Deploy again after changes.

## Operation
Run `npm ci`, then `node test.mjs` from this folder with Node 22 or newer. Tests use a temporary random value. Never put the game PIN into public files, a URL, a Unity asset, or a committed settings file. Keep request bodies out of logs. Use a game-only value. If the secret is absent or invalid the function denies verification.

The browser posts to /api/verify on the same origin. Copy URL preserves the game link when paired. Enter submits, Backspace removes a digit. Success lasts five seconds. On Vercel, use E and Copy URL in Unity. Open the whole URL including the fragment on the other device. Match the five-character GAME label. Unity polls for ten minutes after copying, even if the panel is closed. An approved session is cached for two minutes for pickup. Keep both devices online and the Vercel function in a single region. Bare URLs, Netlify and the local preview do not pair with the live game.

The local six-request-per-minute guard is per function instance. It resets on cold starts and does not coordinate across instances. Configure a persistent provider-level rate limit for POST /api/verify before public use. A four-digit game PIN is unsuitable for real security.

## Local preview
Run `node preview.mjs` in this folder. Open http://127.0.0.1:4173 and use the temporary PIN printed in your terminal. Stop with Ctrl+C. This preview never uses the production secret.
