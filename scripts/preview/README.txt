Candidate About/Preview.png. Sprites come from the local game's Assets.zip, not a live capture.
1. python extract-sprites.py pod=Things/Special/DropPod.psd soil=Terrain/Surfaces/Soil.psd   (writes next to the script)
2. python compose-scene.py                                   (writes before.png and after.png)
3. python <Templates>/Steam/workshop-thumbnail.py --title "Incident Control" --font RimWordFont.ttf --lowercase-o --before before.png --after after.png --accent "#e0644f" --version 1.7 --output About/Preview.png
Ignore the generated .split/.dds/.png files.
