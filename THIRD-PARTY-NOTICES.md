# Third-party notices

Themia bundles the following third-party material. Each notice below applies only to the files
it names.

## WinUI Gallery icon list

- Source: https://github.com/microsoft/WinUI-Gallery, `WinUIGallery/Samples/Iconography/IconsData.json`
  (commit 14a4a1a2b8ddc527dc4a7d5f7e743d7c2bc97db7): the names, code points and search tags of the
  Segoe Fluent Icons glyphs. The glyphs themselves come from the font that ships with Windows; no
  font file is bundled.
- Used for: the icon picker of views and groups, and its search
- Files: `src/Themia.Core/Icons/FluentIconData.g.cs` (converted by `scripts/fluent-icons.py`:
  tags lower-cased and de-duplicated, the `symbol-icon` marker dropped)

```
MIT License

Copyright (c) Microsoft Corporation. All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE
```

## Sample pictures

- Source: illustrations published on Unsplash (https://unsplash.com), each under the Unsplash License
  (https://unsplash.com/license): free to use, commercial use and use inside software included, no
  attribution required (given here all the same).
- Used for: the sample day's pictures: the music widget's album cover, the Gallery widget's pictures, the
  Folder widget's pictures folder, the widget gallery's sample cards and the `sample:` scene wallpapers
- Files: `src/Themia.Sdk/Samples/Pictures/*.jpg` (made by `scripts/sample-pictures.py` from the
  Store wallpapers listed in `store/wallpapers.json`: each scaled and cropped to 16:9, 1600 x 900, and
  re-encoded as JPEG; at run time each is scaled and cropped again to the size a preview asks for, the
  album cover cut to a square of `night-trees`)

- Warm mountains (`warm-mountains.jpg`): by Anna Magenta, https://unsplash.com/illustrations/warm-toned-mountain-landscape-with-foliage-ua598LHEvBE, Unsplash License (https://unsplash.com/license)
- Beach sunset (`beach-sunset.jpg`): by karem adem, https://unsplash.com/illustrations/sunset-over-the-beach-and-mountains-29qWkaivnac, Unsplash License (https://unsplash.com/license)
- Tropical bay (`tropical-bay.jpg`): by Alghozy, https://unsplash.com/illustrations/lush-green-hills-overlooking-a-tropical-beach-and-ocean-fkMae_hrBrI, Unsplash License (https://unsplash.com/license)
- Red canyon (`red-canyon.jpg`): by Alghozy, https://unsplash.com/illustrations/desert-canyon-landscape-with-mesas-and-sparse-vegetation-gOq_ruZyxns, Unsplash License (https://unsplash.com/license)
- Night trees (`night-trees.jpg`): by saatvik 5554, https://unsplash.com/illustrations/silhouetted-trees-under-moon-and-stars-jwBJOj6gakI, Unsplash License (https://unsplash.com/license)
- Cactus island (`cactus-island.jpg`): by WILLIAN REIS, https://unsplash.com/illustrations/tall-cacti-on-rocky-island-in-vast-white-desert-V2P8NmvecQE, Unsplash License (https://unsplash.com/license)
- Desert arch (`desert-arch.jpg`): by Alghozy, https://unsplash.com/illustrations/hiker-stands-on-natural-arch-in-desert-landscape-hjG1ACswZXk, Unsplash License (https://unsplash.com/license)
- Golden dunes (`golden-dunes.jpg`): by Balaji Krishnamurty, https://unsplash.com/illustrations/desert-landscape-with-stylized-sand-dunes-wOddDcCnuZ8, Unsplash License (https://unsplash.com/license)
- Desert cave (`desert-cave.jpg`): by Alghozy, https://unsplash.com/illustrations/lone-figure-stands-at-cave-entrance-overlooking-desert-landscape-P65M-hx199k, Unsplash License (https://unsplash.com/license)
- Pale dunes (`pale-dunes.jpg`): by Alghozy, https://unsplash.com/illustrations/footprints-trail-across-rolling-sand-dunes-under-a-pale-sky-MqdHWXVBWcI, Unsplash License (https://unsplash.com/license)
