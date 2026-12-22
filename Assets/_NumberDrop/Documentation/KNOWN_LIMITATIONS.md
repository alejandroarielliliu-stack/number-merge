# Known limitations

- Art, fonts, colors and the rounded sprite are provisional.
- There is no final music, final composed SFX set, mixer or Android haptics adapter; the current
  SFX are functional procedural placeholders.
- Screen shake is visual only and intentionally affects the board root, not UI controls.
- Visual screenshots validate Editor rendering, not physical notch/cutout behavior on every device.
- No APK, signing, store metadata, analytics, ads, purchases, leaderboards, skins or complex tutorial are included.
- Device-specific thermal, memory and sustained-frame profiling remains pending.

## V3 remaining device validation

- SFX are original procedural placeholders with a complete architecture, not a final composed soundtrack.
- No final music or Android haptics adapter was added.
- Editor screenshots and automated Safe Area simulation cannot prove physical Honor X7 notch,
  gesture-navigation, speaker response, touch ergonomics, frame pacing, temperature or battery behavior.
- APK installation, launch and `logcat` are conditional on an attached ADB device; absence of a device is
  reported rather than inferred.
