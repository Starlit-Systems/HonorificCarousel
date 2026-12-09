# Publishing Notes

These notes are for Starlit Systems maintenance, not in-game usage.

## Account Isolation

Use the `starlit-systems` GitHub account only for this project. Keep this repository's Git identity local to this folder:

```powershell
git config user.name "Starlit Systems"
git config user.email "YOUR_STARLIT_SYSTEMS_NOREPLY_EMAIL"
```

If you use SSH, create a separate key and host alias for this account:

```powershell
ssh-keygen -t ed25519 -C "Starlit Systems" -f "$env:USERPROFILE\.ssh\id_ed25519_starlit_systems"
```

Add this to your SSH config:

```sshconfig
Host github-starlit
  HostName github.com
  User git
  IdentityFile ~/.ssh/id_ed25519_starlit_systems
  IdentitiesOnly yes
```

Then use this remote URL:

```powershell
git remote add origin git@github-starlit:starlit-systems/HonorificCarousel.git
```

## Repositories and install URLs

The source and release assets live in [starlit-systems/HonorificCarousel](https://github.com/starlit-systems/HonorificCarousel). The public install URL in the [README](../README.md#custom-plugin-repository) serves `starlit-systems/DalamudPlugins`. Update that repository's feed explicitly during release publication.

The feed in the source repository is also available as a tester install URL:

```text
https://raw.githubusercontent.com/starlit-systems/HonorificCarousel/main/pluginmaster.json
```

## Version Updates

The maintainer installs and tests through GitHub and the Dalamud feed. When asked to push a player-facing change for testing, publish a versioned release and update both feeds so it can be installed through Dalamud.

For each release:

1. Update `<Version>` in [HonorificCarousel.csproj](../HonorificCarousel/HonorificCarousel.csproj) and the release notes in [CHANGELOG.md](../CHANGELOG.md). Review the staged changes, commit, and push to `main`.
2. Tag that commit using the same four-part version with a `v` prefix, for example `v0.0.0.2`, and push the tag. The [build workflow](../.github/workflows/build.yml) creates the GitHub release with `HonorificCarousel.zip`.
3. Verify the tag build and release asset. Then update only the Honorific Carousel entry in both this repository's [pluginmaster.json](../pluginmaster.json) and the shared [public feed](https://github.com/starlit-systems/DalamudPlugins/blob/main/pluginmaster.json). Set `AssemblyVersion` and pin the install, update, and testing URLs to the matching tag. Review the API level against the packaged manifest when the SDK changes.
4. After publishing the feed changes, verify the raw public feed lists the new version and all three URLs point to that release's asset.

Using an exact release URL prevents a cached feed entry from downloading a ZIP with a different assembly version. See [DECISIONS.md](../DECISIONS.md).

## License Note

This project was built from GoatCorp's SamplePlugin template, which uses `AGPL-3.0-or-later`. Keep the license unless you have a clear legal reason to change it.
