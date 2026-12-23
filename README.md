# SunlightMap

**A world clock for your Windows 11 desktop that can replay three centuries of solar eclipses.**

See what time it is in up to three cities, where the Sun and Moon are overhead, and which parts of the world are in daylight. Switch on **Time Warp** to watch a day pass in seconds or follow the Moon’s shadow across Earth.

[**Download SunlightMap v2.0.1 for Windows 11**](https://github.com/BradOrns/SunlightMap/releases/download/v2.0.1/SunlightMap_v2.0.1.zip) · [Release notes](https://github.com/BradOrns/SunlightMap/releases/tag/v2.0.1) · [Why I created SunlightMap](#why-i-created-sunlightmap)

Free and open source. One portable executable under 1 MB. Runs offline without an installer or account.

![SunlightMap 2.0 shows three city clocks, sunrise and sunset times, a day of moving sunlight, a month of lunar phases, and the February 6, 2027 annular eclipse as seen from Mar del Plata, Argentina.](sunlightmap-2-demo.webp)

*The demo follows the February 6, 2027 annular eclipse. The inset above the widget illustrates the view from Mar del Plata, Argentina.*

## Get started

1. Extract the ZIP to a folder you want to keep and double-click `SunlightMap.exe`.
2. Click a city name below the map. Type a city or country to search 7,284 locations offline. Click a result or use the arrow keys and press **Enter**. Clear the name and press **Enter** to remove a clock. Press **Esc** to cancel.
3. Match the colored dot beside each clock to its pin on the map. Hover over the pin to see when the Sun and Moon rise and set there.

![SunlightMap showing the day and night boundary, Sun and Moon paths, and local clocks for Austin, Tbilisi, and Sydney](sunlight-map.webp)

The map updates every minute using your PC’s clock. Each city shows its local time, date, and UTC offset, including daylight saving time where applicable. SunlightMap remembers your cities, window size, and position.

| To do this | Use |
| --- | --- |
| Move the widget | Drag the map |
| Toggle full screen and restore the previous window | Double-click the map or press **F11** |
| Resize in **Now** mode outside full screen | **Ctrl + scroll**, **Ctrl + Plus**, or **Ctrl + Minus** |
| Reset the size for this display | **Ctrl + 0** |
| Choose 24-hour clocks, always on top, or startup options | Right-click the map |
| Explore another date | Click [Time Warp](#time-warp) at the top of the map |

**Try the eclipse in the demo.** Choose **Mar del Plata, Argentina** as one of your cities. Right-click the map, choose **Solar eclipses → Select eclipse…**, select **2027 Feb 06**, and click **Replay**. Hover over the city pin as the shadow crosses Argentina to see how much of the Sun the Moon covers there.

## Explore the map

Version 2.0.1 adds hover cards for the city pins, Sun, and Moon.

| Hover over | What you’ll see |
| --- | --- |
| City pin | Local sunrise, sunset, moonrise, and moonset in your selected 12- or 24-hour format |
| Sun | Latitude and longitude of the point where the Sun is directly overhead |
| Moon | Phase, percentage illuminated, and coordinates of the point where the Moon is overhead |

Moonset can occur before moonrise on the same date. **None today** means that event does not occur on the displayed date. During midnight sun or polar night, the city card still lists the Moon’s times.

**Sun and Moon paths** are on by default. The pale gold dashed line follows the point where the Sun is directly overhead. The silver dashed line does the same for the Moon. Each track covers the previous and next 12 hours. Arrowheads mark one-hour intervals and point in the direction of travel. They become smaller and fainter as you shrink the widget.

Right-click the map to toggle **Show Sun’s path** or **Show Moon’s path** independently. Switch between them to compare the two tracks. The widget remembers both choices.

The gold curve marks the boundary between day and night. The grid lines are 15° apart. The three coral lines are the Tropic of Cancer, the Equator, and the Tropic of Capricorn. The Sun is always overhead somewhere between the two tropics. Each step east or west represents one hour of solar time. For clock time, use the city clocks.

The Miller cylindrical map extends from 80°N to 72°S. Locations beyond those limits appear at the map edge. If your town is missing from the 7,284 locations, choose a nearby city in the same time zone. Rise and set estimates assume a level horizon and can vary with terrain and atmospheric conditions.

## Time Warp

The "Time Warp" feature lets you move the map forward or back in time. You can see in seconds what the Sun and Moon do over hours, days, months, and years.

Click **Time Warp** on the always-visible switch. Scroll forward or back, or use the right and left arrow keys. Click **Play** or **Pause** in the centered banner over Antarctica, or press **Space** to switch between them. The highlighted side shows the current state. Pausing preserves the displayed speed and direction. The city clocks show local times in violet.

Click the **date and time** at the bottom of the map to pause and edit it. Type a UTC timestamp such as `2027-02-06 15:48:02`, then press **Enter** or click **Apply**. The map stays paused at that instant. Press **Esc** or click **Cancel** to discard the edit and resume any previous playback. You can omit seconds, or enter just a date for midnight UTC.

Calendar entry supports years 0001–9999. Solar and lunar positions far from the present are illustrative. Historical and future city offsets depend on Windows time zone rules. Eclipse shading is available only for 1901–2200.

| Modifier | Paused, per step | Playing, simulated time per second |
| --- | --- | --- |
| None | 1 hour | 1, 3, 6, 12 or 24 hours |
| Ctrl | 1 minute | 10 seconds, 1, 5 or 15 minutes |
| Shift | 1 day | 6, 12 or 24 hours |
| Ctrl + Shift | 10 seconds | 10 seconds in the scroll direction |

During playback, scroll through the slowest rate to reverse. When switching to a range that excludes the current rate, the first notch selects the slowest speed in the scroll direction. The rate stays selected after releasing the keys. Resizing is disabled in Time Warp.

**Now** exits Time Warp and restores resizing. **Home** returns to the current time while keeping Time Warp active. **Esc** exits full screen first, then Time Warp. The original Sun and Moon path settings return when you leave Time Warp. The app always opens at current time in the saved windowed position.

### Solar eclipses

Right-click **Solar eclipses → Select eclipse…**. Choose **2024 Apr 08** for totality or **2027 Feb 06** for annularity. Double-click a row to pause at greatest eclipse, or choose **Replay** to run the six-hour calculation window at five minutes per second. **Previous eclipse** and **Next eclipse** jump to peak. Replay stops at the end of the window. The selector includes all 687 solar eclipses in the embedded catalog (1901–2200).

- Eclipse shadows always shade the daylight map by the fraction of the Sun covered. Hover over the shadow or a city pin for estimated local obscuration. Darkness is enhanced for teaching and does not predict sky brightness.
- The small gray circle locates the shadow axis. Its size is symbolic. **Show central path** draws a thin dashed gray line along that axis. Partial eclipses have no central path. An annular core has a black rim, and a total core is dark. A hybrid event changes between these phases.
- **Hide Sun and Moon during eclipses** clears the enlarged symbols during the calculation window. Their centers show the overhead points. The actual shadow can be far away.
- The map crops the polar regions. Some shadows or tracks can fall outside the view. Times use NASA's tabulated ΔT and approximate UT as UTC. Future predictions can change. The model uses a smooth Earth and Moon and a geometric horizon, so exact contact timing and visibility at the edge of the shadow are approximate.

### Things to try

- **Watch a day go by.** Enter **Time Warp** and press **Space**. At the default speed, each second represents one hour.
- **Follow the Moon for a month.** Pause and turn the wheel until the Sun is near the longitude of a city pin, around local solar noon. Then hold **Shift** and turn the wheel slowly. Each day, at the same time, the Moon is about 12° farther east. It also moves north and south of the equator, so it draws a wave across the map in about four weeks. Hover over the Moon to see its phase change from New Moon to Full Moon and back.
- **Follow the Sun for a year.** While paused, hold **Shift** and turn the wheel through 365 days. The Sun moves north to the Tropic of Cancer (the upper coral line) in June and south to the Tropic of Capricorn (the lower coral line) in December. It also drifts a few degrees east and west. Together, these two movements make a figure-eight shape called the *analemma*.
- **See the seasons in the shadow.** Go to about March 20 or September 22 (the equinoxes). The edge of night runs almost straight from north to south, and every place gets about 12 hours of daylight. Go to about June 21 or December 21 (the solstices). The edge of night curves far over one pole, which gets 24 hours of daylight, while the other pole gets none.
- **Find an eclipse.** Replay February 6, 2027. Compare the Moon icon over Brazil with the moving shadow farther south.
- **Plan a day.** Move to a date and hover over a city pin to see its sunrise, sunset, moonrise, and moonset times for that date, such as a birthday or a trip.
- **Ask a question first.** In a class, ask the students to guess where the Sun or Moon will be in 6 hours, a week, or a month. Then use the wheel to show the answer.

## Window and startup options

The artwork adapts as you resize the widget. Below 800 pixels wide, the Sun and Moon use simple, high-contrast shapes. From 800 through 1,200 pixels, shading and lunar seas appear. Above 1,200 pixels, the Moon also shows craters and faint rays around Tycho.

The right-click menu also has **Increase size**, **Decrease size**, **Reset size**, **Minimize**, and **Exit**.

SunlightMap saves city and display choices immediately and saves window position and size after a half-second pause. Settings are stored in `%LOCALAPPDATA%\SunlightMap\widget.txt`. To restore the defaults, close the widget and delete that file.

**Start with Windows** is off by default. Enabling it creates a shortcut in your Windows Startup folder. Turn it off before moving or deleting `SunlightMap.exe`, then turn it on again from the new location if desired.

## Build and test

SunlightMap uses C# and Windows Forms. The build script uses the 64-bit .NET Framework compiler included with Windows 11, so you do not need Visual Studio or the .NET SDK. It embeds the display scaling manifest, map, city data, and notices in a single executable.

Open Command Prompt in the source directory and run the build script.

```bat
build.cmd
```

Then run the self-tests.

```bat
SunlightMap.exe --test
```

The self-tests check the map projection, solar and lunar calculations, path direction and settings, Time Warp controls, time zones, city selection, hover cards, resizing, and startup shortcut handling. They also verify eclipse positions, navigation and double-click restore. They write `preview*.png` and `timing.txt` (Time Warp frame times) to the working directory and use a temporary folder for the shortcut test.

## Data credits

Solar eclipse predictions by Fred Espenak and Jean Meeus, [NASA Five Millennium Catalog](https://eclipse.gsfc.nasa.gov/SEcat5/SEcatalog.html). The embedded `eclipses.txt` covers 687 events from 1901 through 2200. To regenerate it, download the [NASA CSV](https://eclipse.gsfc.nasa.gov/eclipse_besselian_from_mysqldump2.csv) and run `python make_eclipses.py eclipse_besselian_from_mysqldump2.csv`. Python and network access are unnecessary for building or running the widget.

Map outlines and Great Lakes data come from [Natural Earth](https://www.naturalearthdata.com/). The location index uses [city-timezones](https://github.com/kevinroberts/city-timezones) and Windows time zone mappings from [Unicode CLDR](https://cldr.unicode.org/). See [Notices.txt](Notices.txt) for third-party licenses and attribution.

## License

SunlightMap is released under the [MIT License](LICENSE). See [Notices.txt](Notices.txt) for the terms that apply to third-party data.

## Why I Created SunlightMap

*What time is it in Tbilisi?*

An American expat friend of mine now lives in Tbilisi, Georgia. I got tired of opening a browser every time I wanted to know what time it was there. I wanted to be able to glance at my desktop. That got me thinking about a little black-and-white map I used to keep on my Commodore Amiga 3000’s Workbench desktop back in the 1990s. It was called *SunClock*, and I downloaded it in an engineering lab at the University of Florida, from an Aminet mirror at the University of Hawaii.

I remember how quickly things changed in the computer labs at the University of Florida. One semester (Fall 1994), it seemed like everyone was using WordPerfect. The next (spring 1995 — Florida doesn’t have winter 😀), everyone was using Netscape. It was in an engineering lab at UF that I downloaded *SunClock* from an Aminet mirror at the University of Hawaii.

More than three decades later, I finally got to see it again, in all its 1-bit glory:

![Amiga SunClock’s black-and-white Workbench map showing daylight over the Americas and night across much of Asia](amiga-sunclock.png)

*Amiga SunClock v1.0, reconstructed from the original bitmap and daylight algorithm. The 126 × 63 pixel map is shown here at five times its original size.*

**Mark Waggoner** brought [SunClock](https://ftp.fau.de/aminet/util/time/sunclock.readme) to the Amiga in December 1991, building on earlier versions by John Mackin and John Walker. In 1992, Fred Fish included it on disk #704 of his Amiga software library, complete with [source code](https://ftp.fau.de/aminet/util/time/sunclock.lha).

Double-clicking that little map filled the screen. Double-clicking again brought it back to the desktop. SunlightMap does the same thing. Thank you, Mark, for making something so memorable that I still wanted it on my Windows desktop all these years later.

Once I had the world clock I wanted, I was curious about the paths the Sun and Moon trace across the map, and I wanted to see them *move* across the map. And that’s why I added **Time Warp**. Eventually, I altered the program so that I can watch the Moon’s shadow cross Earth during any of 687 solar eclipses.

### My first public GitHub project

I recently looked up my University of Florida transcript. In the fall of 1994, I took CGS 3422, *Computer Programming for Engineers*. The language was FORTRAN 77.

I got a D.

That same semester, it seemed like everyone in the computer labs were using WordPerfect. By the next one (spring 1995 — Florida doesn’t have winter 😀), everyone was using Netscape, and I was working part-time in the College of Engineering’s publications office, which put out a glossy quarterly called *The Florida Engineer*. My boss had wanted me to work on information kiosks for the college. Then Netscape changed everything, and I became the original HTML programmer for the University of Florida’s website.

In 2018, I had a debilitating stroke that affected my cognitive abilities and cost me my career in engineering.

In 2026, AI gave me a way to build things again. With the help of Gemini Neon, Claude Opus 5.5, and GPT 6.3 Astra, I developed and published this, my first open-source project on GitHub. I simply couldn’t have done it without them!

I don’t know the first thing about C#, the language SunlightMap is written in, but I don't have to. I think of AI as a translator: just as it can turn English into French, it can turn my plain-English instructions into C# or Python. What it can’t do is decide what this little map should be. I chose the features, tested the builds, and sent things back until they looked right to me.

I built SunlightMap first and foremost for myself, and now I can see what time it is in Tbilisi at a glance. I’m sharing it freely in the hope that you’ll enjoy it, too. If you’d like it to do something different, you’re welcome to customize your own copy (with or without the help of AI) or submit a pull request.

In the early 1990s, Amiga enthusiasts had Aminet, an Internet archive where programmers from around the world freely shared their creations. In many respects, it was to us what GitHub is to software developers today. Back then, I was downloading someone else’s software from Aminet. Today, I’m uploading my own to GitHub.

I rather like the symmetry of that.

` — Brad Orns
` Leander, Texas
