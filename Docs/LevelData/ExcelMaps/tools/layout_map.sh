#!/bin/bash
# Ground model at the map's area, its top picture and zones, then the layout. Run from the project folder.
#   bash Docs/LevelData/ExcelMaps/tools/layout_map.sh map03_dao_nui_lua [extra layout_auto.py args]
#   bash Docs/LevelData/ExcelMaps/tools/layout_map.sh map02a_beach_resort    (second island of a theme: Map 2a)
set -e
M=$1; shift; P=Docs/LevelData/ExcelMaps/tools
[[ $M =~ ^map([0-9][0-9][a-z]?)_ ]] && TAG=${BASH_REMATCH[1]}
A=${AREA:-$(python $P/map_area.py $M)}
mkdir -p Assets/Art/$M/background
python $P/make_ground_glb.py Docs/LevelData/MapAssets/$M/background/ground_top.png Assets/Art/$M/background/background_no_wall_$TAG.glb --area $A
python $P/make_ground_top.py Assets/Art/$M/background/background_no_wall_$TAG.glb
python $P/detect_ground.py > /dev/null
python $P/layout_auto.py $M "$@"
