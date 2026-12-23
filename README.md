# SunlightMap

SunlightMap is a lightweight (under 1 MB), resizable Windows 11 desktop widget packaged as a single, offline, portable app, written in C#. It displays daylight and darkness across the globe, the current positions of the Sun and Moon, the Moon’s phase, and local times in up to three cities of your choice. It updates every minute using your PC’s clock and remembers your selected cities, window position, and size. No installation, account, or internet connection needed!

**Version 2.0.1 adds hover cards for city pins, the Sun, and the Moon.** [Download SunlightMap v2.0.1 for Windows 11](https://github.com/BradOrns/SunlightMap/releases/download/v2.0.1/SunlightMap_v2.0.1.zip) · [Release notes](https://github.com/BradOrns/SunlightMap/releases/tag/v2.0.1)

![SunlightMap 2.0 shows three city clocks, sunrise and sunset times, a day of moving sunlight, a month of lunar phases, and the February 6, 2027 annular eclipse as seen from Mar del Plata, Argentina.](sunlightmap-2-demo.webp)

![SunlightMap showing the day and night boundary, Sun and Moon paths, and local clocks for Austin, Tbilisi, and Sydney](sunlight-map.webp)

The artwork adapts as you resize the widget. Below 800 pixels wide, the Sun and Moon use simple, high-contrast shapes. From 800 through 1,200 pixels, shading and lunar seas appear. Above 1,200 pixels, the Moon also shows craters and faint rays around Tycho.

## Why Choose SunlightMap?

- **One file.** A single `SunlightMap.exe`. No installer, account, runtime download, or internet connection.
- **A widget, not a wallpaper.** It floats on the desktop. You can move it, resize it, and keep it on top of other windows.
- **Sun and Moon.** It shows the points where the Sun and Moon are directly overhead, the Moon phase, and the percentage of the Moon that is lit.
- **Sun and Moon times.** Hover over a city pin to see sunrise, sunset, moonrise, and moonset for that city’s local date.
- **Offline city search.** Select from 7,284 cities and countries. Clocks include daylight saving time.

## Get started

1. Extract `SunlightMap_v2.0.1.zip` to a folder that you will keep.
2. Double-click `SunlightMap.exe`.
3. If Windows shows “Windows protected your PC,” click **More info**, then click **Run anyway**.
4. Click a city name below the map.
5. Type a city or country name.
6. Click a result, or use the arrow keys and press **Enter**.
7. Drag the map to move the widget. Double-click the map or press **F11** for full screen. Repeat to restore the previous size and position. The map stays centered without stretching.
8. Outside Time warp and full screen, hold **Ctrl** and turn the mouse wheel to resize the widget. You can also use **Ctrl + Plus** and **Ctrl + Minus**. Press **Ctrl + 0** to reset the size for the current display.
9. Right-click the map to turn on **Start with Windows**, **Always on top**, or **24-hour clocks**.
10. Click **Time Warp** at the top of the map to move through time with the mouse wheel. See [Time warp](#time-warp).

Each clock’s colored dot matches its map pin. The clock shows local time, date, and UTC offset, including daylight saving time where applicable. To remove a clock, clear its city name and press **Enter**. Press **Esc** to cancel an edit.

## Explore the map

| Hover over | What you’ll see |
| --- | --- |
| City pin | Local sunrise, sunset, moonrise, and moonset in your selected 12- or 24-hour format |
| Sun | Latitude and longitude of the point where the Sun is directly overhead |
| Moon | Phase, percentage illuminated, and coordinates of the point where the Moon is overhead |

Moonset can occur before moonrise on the same date. **None today** means that event does not occur on the displayed date. During midnight sun or polar night, the city card still lists the Moon’s times.

**Sun and Moon paths** are on by default. The pale gold dashed line follows the point where the Sun is directly overhead. The silver dashed line does the same for the Moon. Each track covers the previous and next 12 hours. Arrowheads mark one-hour intervals and point in the direction of travel. They become smaller and fainter as you shrink the widget.

Right-click the map to toggle **Show Sun’s path** or **Show Moon’s path** independently--which is useful for educational purposes and demonstrating that the Moon's orbit is not in line with the Sun's path across the globe. The widget remembers both choices.

The gold curve marks the boundary between day and night. The grid lines are 15° apart. The three coral lines are the Tropic of Cancer, the Equator, and the Tropic of Capricorn. The Sun is always overhead somewhere between the two tropics. Each step east or west represents one hour of solar time. For clock time, use the city clocks.

The Miller cylindrical map extends from 80°N to 72°S. Locations beyond those limits appear at the map edge. If your town is missing from the 7,284 locations, choose a nearby city in the same time zone. Rise and set estimates assume a level horizon and can vary with terrain and atmospheric conditions.

## Time warp

Time warp lets you move the map forward or back in time. You can see in seconds what the Sun and Moon do over days, months, and years.

Click **Time Warp** on the always-visible switch. Scroll forward or back, or use the right and left arrow keys. Click **Play** or **Pause** in the centered banner over Antarctica, or press **Space** to switch between them. The highlighted side shows the current state. Pausing preserves the displayed speed and direction. The city clocks show local times in violet.

Click the **date and time** at the bottom of the map to pause and edit it. Type a UTC timestamp such as `2027-02-06 15:48:02`, then press **Enter** or click **Apply**. The map stays paused at that instant. Press **Esc** or click **Cancel** to discard the edit and resume any previous playback. You can omit seconds, or enter just a date for midnight UTC.

Calendar entry supports years 0001–9999. Solar and lunar positions far from the present are illustrative. Historical and future city offsets depend on Windows time zone rules. Eclipse shading is available only for 1901–2200.

| Modifier | Paused, per step | Playing, simulated time per second |
| --- | --- | --- |
| None | 1 hour | 1, 3, 6, 12 or 24 hours |
| Ctrl | 1 minute | 10 seconds, 1, 5 or 15 minutes |
| Shift | 1 day | 6, 12 or 24 hours |
| Ctrl + Shift | 10 seconds | 10 seconds in the scroll direction |

During playback, scroll through the slowest rate to reverse. When switching to a range that excludes the current rate, the first notch selects the slowest speed in the scroll direction. The rate stays selected after releasing the keys. Resizing is disabled in Time warp.

**Now** exits Time warp and restores resizing. **Home** returns to the current time while keeping Time warp active. **Esc** exits full screen first, then Time warp. The original Sun and Moon path settings return when you leave Time warp. The app always opens at current time in the saved windowed position.

### Solar eclipses

Right-click **Solar eclipses → Select eclipse…**. Choose **2024 Apr 08** for totality or **2027 Feb 06** for annularity. Double-click a row to pause at greatest eclipse, or choose **Replay** to run the six-hour calculation window at five minutes per second. **Previous eclipse** and **Next eclipse** jump to peak. Replay stops at the end of the window. The selector includes all 687 solar eclipses in the embedded catalog (1901–2200).

- Eclipse shadows always shade the daylight map by the fraction of the Sun covered. Hover over the shadow or a city pin for estimated local obscuration. Darkness is enhanced for teaching and does not predict sky brightness.
- The small gray circle locates the shadow axis. Its size is symbolic. **Show central path** draws a thin dashed gray line along that axis. Partial eclipses have no central path. An annular core has a black rim, and a total core is dark. A hybrid event changes between these phases.
- **Hide Sun and Moon during eclipses** clears the enlarged symbols during the calculation window. Their centers show the overhead points. The actual shadow can be far away.
- The map crops the polar regions. Some shadows or tracks can fall outside the view. Times use NASA's tabulated ΔT and approximate UT as UTC. Future predictions can change. The model uses a smooth Earth and Moon and a geometric horizon, so exact contact timing and visibility at the edge of the shadow are approximate.

### Things to try

- **Watch a day go by.** Press **Space**. The Sun moves west across one grid line (15°) each second, and night follows it around the world.
- **Follow the Moon for a month.** Turn the wheel until the Sun is over one of your city pins, so it is about noon there. Then hold **Shift** and turn the wheel slowly. Each day, at the same time, the Moon is about 12° farther east. It also moves north and south of the equator, so it draws a wave across the map in about four weeks. Hover over the Moon to see its phase change from New Moon to Full Moon and back.
- **Follow the Sun for a year.** Hold **Shift** and turn the wheel through 365 days. The Sun moves north to the Tropic of Cancer (the upper coral line) in June and south to the Tropic of Capricorn (the lower coral line) in December. It also drifts a few degrees east and west. Together, these two movements make a figure-eight shape called the *analemma*.
- **See the seasons in the shadow.** Go to about March 20 or September 22 (the equinoxes). The edge of night runs almost straight from north to south, and every place gets about 12 hours of daylight. Go to about June 21 or December 21 (the solstices). The edge of night curves far over one pole, which gets 24 hours of daylight, while the other pole gets none.
- **Find an eclipse.** Replay February 6, 2027. Compare the Moon icon over Brazil with the moving shadow farther south.
- **Plan a day.** Move to a date and hover over a city pin to see its sunrise, sunset, moonrise, and moonset times for that date, such as a birthday or a trip.
- **Ask a question first.** In a class, ask the students to guess where the Sun or Moon will be in 6 hours, a week, or a month. Then use the wheel to show the answer.

## Window and startup options

The right-click menu also has **Increase size**, **Decrease size**, **Reset size**, **Minimize**, and **Exit**.

SunlightMap saves city and display choices immediately and saves window position and size after a half-second pause. Settings are stored in `%LOCALAPPDATA%\SunlightMap\widget.txt`. To restore the defaults, close the widget and delete that file.

**Start with Windows** is off by default. Enabling it creates a shortcut in your Windows Startup folder. Turn it off before moving or deleting `SunlightMap.exe`, then turn it on again from the new location if desired.

## Build and test

SunlightMap uses C# and Windows Forms. The build script uses the 64-bit .NET Framework compiler included with Windows 11, so you do not need Visual Studio or the .NET SDK. It embeds the display scaling manifest, map, city data, and notices in a single executable.

From the source directory, run this command in Command Prompt:

```bat
build.cmd
```

To run the self-tests, run:

```bat
SunlightMap.exe --test
```

The self-tests check the map projection, solar and lunar calculations, path direction and settings, Time warp controls, time zones, city selection, hover cards, resizing, and startup shortcut handling. They also verify eclipse positions, navigation and double-click restore. They write `preview*.png` and `timing.txt` (Time warp frame times) to the working directory and use a temporary folder for the shortcut test.

## Data credits

Solar eclipse predictions by Fred Espenak and Jean Meeus, [NASA Five Millennium Catalog](https://eclipse.gsfc.nasa.gov/SEcat5/SEcatalog.html). The embedded `eclipses.txt` covers 687 events from 1901 through 2200. To regenerate it, download the [NASA CSV](https://eclipse.gsfc.nasa.gov/eclipse_besselian_from_mysqldump2.csv) and run `python make_eclipses.py eclipse_besselian_from_mysqldump2.csv`. Python and network access are unnecessary for building or running the widget.

Map outlines and Great Lakes data come from [Natural Earth](https://www.naturalearthdata.com/). The location index uses [city-timezones](https://github.com/kevinroberts/city-timezones) and Windows time zone mappings from [Unicode CLDR](https://cldr.unicode.org/). See [Notices.txt](Notices.txt) for third-party licenses and attribution.

## License

SunlightMap is released under the [MIT License](LICENSE). Third-party data keeps its own terms; see [Notices.txt](Notices.txt).

## Why I Created SunlightMap

I grew tired of repeatedly opening a web browser to find out what time it was in Tbilisi, Georgia, where a friend of mine lives.

I also remembered a little black-and-white map that sat on my Commodore Amiga’s Workbench desktop back in the 1990s. More than three decades later, I finally got to see it again.

![Amiga SunClock’s black-and-white Workbench map showing daylight over the Americas and night across much of Asia](amiga-sunclock.png)

*Amiga SunClock v1.0, reconstructed from the original bitmap and daylight algorithm. The 126 × 63 pixel map is shown here at five times its original size.*

**Mark Waggoner** brought [SunClock](https://ftp.fau.de/aminet/util/time/sunclock.readme) to the Amiga in December 1991, building on earlier versions by John Mackin and John Walker. In 1992, Fred Fish included it on disk #704 of his Amiga software library, complete with [source code](https://ftp.fau.de/aminet/util/time/sunclock.lha).

Double-clicking that little map filled the screen. Double-clicking again brought it back to the desktop. SunlightMap does the same thing. Thank you, Mark, for making something I still wanted on my Windows desktop all these years later.

My own curiosity about the paths traveled by the Sun and Moon led me to develop Time Warp, which eventually grew into an interactive astronomical visualization tool capable of replaying three centuries of solar eclipses.

I built SunlightMap first and foremost for myself. I’m sharing it freely in the hope that others will find it as useful, fascinating, and educational as I do. If you’d like it to do something different, you’re welcome to customize your own copy or submit a pull request.
