<p align="center"><img src="docs/icon.png" width="128" alt="Hop icon"></p>
<h1 align="center">Hop</h1>
<p align="center">Connect AirPods to a Windows PC. For real.</p>
<p align="center"><img src="docs/screenshot.png" width="860" alt="The Hop window: battery, mode, output and automatic switching"></p>

Hop is an app I made to (actually) connect AirPods to a Windows PC.

I had already tried other apps, but I always had problems and they never worked the way I wanted. The AirPods disconnected for no apparent reason, the microphone didn't work, and other times I just couldn't connect them at all, with clunky procedures.

I tried to recreate an experience that's as smooth as possible, both when switching between input/output devices on Windows and between Apple devices. Of course it's hard to get the same immediacy, and there may still be some friction.

## What it does

- **Keeps your sound on your AirPods.** When they connect, what the PC plays goes there, even from apps that insist on the speakers.
- **Music or Calls.** Music gives you the best sound and uses the PC microphone. Calls uses the AirPods microphone.
- **Shows the battery** of both AirPods and the case.
- **Switches between PC and iPhone** on its own. This is the part that still needs the most testing.
- **Lists your real outputs**, wired headphones included, and remembers the ones you've used.

Available in English, Italian, French, Spanish, Chinese and Japanese.

## Install

You need Windows 11 (64-bit) and Bluetooth. Nothing else to install, no administrator rights.

1. Download `Hop.exe` from [Releases](https://github.com/ryannen/hop-audio/releases) and put it in a folder where it can stay.
2. Open it. If Windows says "Windows protected your PC", click **More info**, then **Run anyway**. It happens because the app isn't signed.
3. If your AirPods aren't paired with the PC yet, click **Pair…**

To switch with the iPhone, turn on **Automatic Switching** (this also starts Hop with Windows). Then on the iPhone open **Settings**, tap your AirPods and set **Connect to This iPhone** to **Automatically**.

## Good to know

- So far it's only been tested with AirPods Pro 2 (USB-C). It should work with other AirPods too, but I can't test them myself: if you have a different model, let me know how it goes.
- While an app uses the AirPods microphone, the sound gets worse: 16 kHz mono instead of 48 kHz stereo. It's a Bluetooth limit on Windows, I can't fix it. Hop goes back to full quality as soon as the microphone is free.
- In Music, the AirPods microphone is hidden from Windows, so no app can take it. If a website was using it, reload the page or choose Calls. It comes back when you quit Hop.
- Calls is also louder than Music. Adjust the volume once during a call and Hop remembers it. I'm still looking for a better way.
- If your browser ignores the mode, set its microphone to **Default**. Browsers remember the one you picked by hand.
- To keep sound where you want it, Hop can temporarily hide the other outputs in Windows. They come back when you change output, disconnect the AirPods or quit.
- When the AirPods disconnect, music on the PC pauses instead of coming out of the speakers.
- Battery goes in steps of 10%.

## Found a bug?

Please [report it here](https://github.com/ryannen/hop-audio/issues/new?template=problem.yml), so I can keep improving it. Some problems will probably only come up once more people use it. From the app, **Support → Report a Problem…** fills in the technical details for you.

## What Hop changes in Windows

- **Default output and microphone**, according to what you choose.
- **Visibility of audio devices:** it can hide outputs and, in Music, the AirPods microphone. Quitting Hop brings them back.
- **Start with Windows**, only while Automatic Switching is on.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user. The only case is **Report a Problem…**, which opens GitHub in your browser with the technical details already filled in: you see them before sending. Hop doesn't record anything. It reads the battery from the Bluetooth signal your AirPods already broadcast. When you choose Calls it opens the AirPods microphone for a few seconds, so a call can start without a gap. That's why Windows may show the microphone icon, but Hop never reads or saves that audio. Settings are kept in the registry, under `HKCU\Software\Hop`.

## Uninstall

1. Turn off **Automatic Switching**.
2. Right-click the icon near the clock and choose **Quit**.
3. Delete `Hop.exe`. To remove the settings too: `reg delete HKCU\Software\Hop /f`

## Build it yourself

```powershell
powershell -ExecutionPolicy Bypass -File src/build.ps1
```

It uses the C# compiler that comes with Windows.

## Want to help?

- **Try it with your AirPods.** I only have one model, so [tell me how it goes](https://github.com/ryannen/hop-audio/issues) with yours.
- **Add or fix a language.** Copy `src/lang/en.txt`, translate it and build: it shows up in the app by itself.
- **Fix something.** Pull requests are welcome, under the same GPLv3 license.

## Code signing policy

Releases aren't signed yet. Hop is going to apply for free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers, reviewers and approvers: [ryannen](https://github.com/ryannen)
- Every release is built by GitHub Actions from this repository.
- Privacy policy: see [Privacy](#privacy).

## License

Hop is open source. Copyright 2026 ryannen, [GPLv3](LICENSE): you can use it, change it and share it, as long as what you share stays open under the same license and keeps the credits.

The Hop name and icon aren't part of that (GPLv3, section 7e): if you publish your own version, please give it its own.

If you like Hop, there's a **Donate** button in the app (Bitcoin and Lightning).

Made by ryannen with the help of AI (Claude), no shame in that. Thanks to the OpenPods and LibrePods projects for figuring out the Bluetooth protocol. Hop is an independent project, not affiliated with Apple. AirPods and iPhone are trademarks of Apple Inc.
