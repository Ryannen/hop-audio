<p align="center"><img src="docs/icon.png" width="128" alt="Hop icon"></p>
<h1 align="center">Hop</h1>
<p align="center">Your AirPods follow your hands.</p>
<p align="center"><img src="docs/hop.gif" width="400" alt="Hop pairing, connecting and following the AirPods in and out of your ears"></p>

**Touch your PC, and your AirPods come to it.**

**Unlock your iPhone or your iPad, and your PC lets them go.**

That's it. That's the app.

## Five steps to hear a song

Between an iPhone and a Mac, AirPods just follow you. You never think about it.

Then you sit down at a Windows PC. You open Settings. You open Bluetooth. You look for your AirPods. You click Connect. You wait. And sometimes it works.

Every day. For a pair of headphones that were made to have no wires.

## The best button is no button

I could have made a better Connect button. But you'd still have to look for it.

Your hands already say what you want. When you reach for the mouse, you want your PC. When you unlock your iPhone, you want your iPhone. When you unlock your iPad, you want your iPad. So Hop watches for that, and nothing else.

Move the mouse, press a key, open the lid: your AirPods come to the PC in a few seconds, even if your iPhone is playing. Unlock your iPhone or iPad: the PC pauses and lets go at once, even in the middle of a film.

The last thing you touched wins. Except during a call, because nobody should ever lose a call to a pair of headphones.

## How does it know?

Your iPhone and your iPad are already saying it. All day long, over Bluetooth, they tell the devices around them whether they're locked or in use.

Hop listens. It doesn't connect to them, doesn't send them anything, and there's no app to install on them.

## One more thing

Take an AirPod out, and the sound moves to the PC. Put it back, and it returns.

## It's one file

A quarter of a megabyte. No installer, no account, no driver to make it work. Hop uses the Bluetooth you already have: if Hop stops, your Bluetooth keeps working and your sound goes back as it was.

Calls, lessons, music, videos, games: it works with whatever you use, with nothing to set up. In English, Italian, French, Spanish, Chinese and Japanese.

## What it doesn't do

Focus means saying no. Hop doesn't switch noise cancellation, because pressing and holding the stem already does. It doesn't give you a stereo microphone, because on Windows that takes a driver. There are apps that do both, and if that's what you need, use one of those.

Hop does one thing: your AirPods, where you are. Every version has to get through dozens of simulated everyday situations before it reaches you, from lost connections to calls that start at the wrong moment.

## Install

> This page describes Hop 0.3.0, coming soon. The version you can download today, 0.2.0, doesn't let go when you unlock your iPhone or iPad yet.

You need Windows 11 (64-bit) and Bluetooth. Nothing else to install, no administrator rights (only to update the Bluetooth driver, if you want to).

1. Download `Hop.exe` from [Releases](https://github.com/ryannen/hop-audio/releases) and put it in a folder where it can stay.
2. Open it. If Windows says "Windows protected your PC", click **More info**, then **Run anyway**. It happens because the app isn't signed.
3. If your AirPods aren't paired with the PC yet, Hop is already looking for them: just follow the three steps on the screen.

Hop starts with Windows, so your AirPods follow you without opening anything. To let the iPhone take them back too, on the iPhone open **Settings**, tap your AirPods and set **Connect to This iPhone** to **Automatically**.

## Good to know

- So far it's only been tested on my PC, with AirPods Pro 2 (USB-C). It should work with other PCs and other AirPods too, but I can't test them myself: if yours are different, let me know how it goes.
- Hop lets go when an iPhone or iPad near you is unlocked, and it can't tell whose it is: it only goes by how strong the signal is. If somebody next to you unlocks theirs, touch your PC and the AirPods come back. It works with my iPhone and my iPad. Other models should work too, because they speak the same way, but I can't test them: tell me how it goes with yours. Macs don't count yet. Apple doesn't document these signals, so an update could change them.
- While an app uses the AirPods microphone, the sound gets worse: 16 kHz mono instead of 48 kHz stereo. It's a Bluetooth limit on Windows, I can't fix it. Hop goes back to full quality as soon as the microphone is free.
- For the best sound during a call too, choose the PC microphone in that app.
- Some apps keep the microphone busy even when you mute yourself. The sound goes back to full quality when the call ends.
- Hop checks the quality of calls on its own: if your PC can do better, during a call it shows **Update Bluetooth…**. You also find it under **⋯ → Support**. Hop also checks by itself about once a month: you can install the update or continue anyway. It looks for a newer driver in Microsoft's catalog, checks that it's certified and made for your adapter, and installs it if you say yes. If there isn't one, it opens a web search for your PC.
- Calls are also louder than music. Adjust the volume once during a call and Hop remembers it. I'm still looking for a better way.
- If a website keeps using the AirPods microphone, choose another one in its settings. Browsers remember the one you picked by hand.
- To keep sound where you want it, Hop can temporarily hide the other outputs in Windows. They come back when you change output, disconnect the AirPods or quit.
- When the AirPods disconnect, music on the PC pauses instead of coming out of the speakers.
- One of your AirPods tells the PC what both are doing, but is only up to date about itself. Take out just the other one while something is playing and Hop can take a minute or two to notice. Play or pause, and it notices at once.
- Battery goes in steps of 10%.

## Found a bug?

Please [report it here](https://github.com/ryannen/hop-audio/issues/new?template=problem.yml), so I can keep improving it. Some problems will probably only come up once more people use it. From the app, **⋯ → Support → Report a Problem…** fills in the technical details for you.

## What Hop changes in Windows

- **Default output**, according to what you choose, and **default microphone**: when the AirPods connect, it stays the PC's.
- **Sound of each app on the AirPods**, turned off while you have one out. Put it back, or quit Hop, and it returns as it was.
- **Visibility of audio devices:** it can hide outputs. Quitting Hop brings them back.
- **Bluetooth driver**, only if you choose to update it. To go back: Device Manager → your Bluetooth adapter → Properties → Driver → Roll Back Driver.
- **Start with Windows.** You can turn it off in **Settings → Apps → Startup**.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user, except for the model of your Bluetooth adapter, to check for a newer driver, and a daily look at GitHub, to check for a newer Hop. There are four cases. **Report a Problem…** opens GitHub in your browser with the technical details already filled in: you see them before sending. **Update Bluetooth…** looks up your Bluetooth adapter's model in Microsoft's catalog, and Hop does the same on its own about once a month, when you open it. If there's no driver, **Search the Web…** opens Google with the models of your adapter and PC, only if you click it. **Check for Updates…** asks GitHub for the list of Hop versions, and Hop does the same on its own once a day, without sending anything about you. Hop doesn't record what you do or hear: it only keeps a small diary of its own connections and errors, with no names or addresses, in `%LOCALAPPDATA%\Hop`. A summary goes into a report, if you send one. It reads the battery, and whether they're in your ears, from the Bluetooth signal your AirPods already broadcast. From the signals that iPhones and iPads already broadcast, it notices when one near you is unlocked, and forgets it at once. It never opens the microphone. Settings are kept in the registry, under `HKCU\Software\Hop`.

## Uninstall

1. Right-click the icon near the clock and choose **Quit**.
2. Delete `Hop.exe`. To remove what's left: `reg delete HKCU\Software\Hop /f` and `reg delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Hop /f`, and the folder `%LOCALAPPDATA%\Hop`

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
