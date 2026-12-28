# Updates install themselves, trusting this repo's releases

The tracker downloads each new release and installs it by itself, without asking, whenever no Game is on: a fix that waits for the player to run an installer mostly doesn't arrive. It takes only the installer of this repo's latest GitHub release, over HTTPS, and only when the file has the SHA-256 that GitHub gives for it. That catches a damaged download, not a hijacked account: whoever can publish a release here can run a program on every PC that has the tracker. We accept that, and rely on two-factor authentication on the account.

## Considered Options

- **Signing each release with our own key**, checked by the tracker before it installs. It would hold even if the GitHub account were taken over, but someone has to keep the key safe and use it at every release, and losing it would cut every installed copy off from updates.
- **Telling the player that there is an update.** Safer, but it keeps the step this is meant to remove.
- **An update framework such as Velopack.** It would bring smaller downloads, but replace an installer that already updates in place, silently and without administrator rights.
