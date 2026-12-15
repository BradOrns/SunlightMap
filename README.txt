Sunlight Map for Windows 11

Run SunlightMap.exe directly. No installation, account or internet connection is needed.
The map uses the Miller cylindrical projection from 80°N to 72°S. Locations beyond these limits have edge pins. Their clocks and sunrise and sunset times use their actual coordinates and time zones.
The map follows the PC clock, recalculating sunlight once per minute. The gold curve marks the geometric horizon. Hover over the Sun to see the latitude and longitude where it is directly overhead, in decimal degrees. Twilight shading is approximate.

The Moon marks the approximate point on Earth where it is overhead. Its illuminated portion follows the phase, with waxing light on the right and waning light on the left. Hover for the phase, percentage illuminated, latitude and longitude. The map and Moon update every minute, offline.

Hover over a city pin for sunrise and sunset on that city's current local date. Times follow the clock format and local daylight saving rules. They assume a level horizon and standard atmospheric refraction. Terrain and weather can affect observed times.

Hold Ctrl and scroll over the map to resize. Drag the map to move it.
Right-click the map for Always on top, 24-hour clocks, Reset size, Minimize and Exit.
Check Start with Windows to launch Sunlight when you sign in. Uncheck it to remove the shortcut from your Windows Startup folder. The option is off by default and applies only to your account. If moving the app, uncheck it first and enable it again from the new location.

Click a location name and type a city or country. Select a result with the mouse or arrow keys and Enter. A country search lists cities so you can choose the relevant time zone. The offline index is selective. For an unlisted town choose a nearby city in the same time zone.
Delete the text and press Enter to clear a clock. Escape cancels editing.
Windows provides local time and daylight saving rules. Update Windows if time-zone rules change.
Settings are saved on normal close in %LOCALAPPDATA%\SunlightMap\widget.txt. Delete that file while the app is closed to restore defaults.

To rebuild, open a command prompt in the source folder and run build.cmd. Uses the included Windows .NET Framework compiler. SunlightMap.exe --test runs self-checks and writes preview.png in the working directory.
See Notices.txt for data sources and licenses.
