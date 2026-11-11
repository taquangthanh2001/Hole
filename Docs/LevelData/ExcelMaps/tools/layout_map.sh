#!/bin/bash
# Ground model at the map's area, its top picture and zones, then the layout. Run from the project folder.
#   bash Docs/LevelData/ExcelMaps/tools/layout_map.sh map03_dao_nui_lua [extra layout_auto.py args]
set -e
M=$1; shift; NN=${M:3:2}; P=Docs/LevelData/ExcelMaps/tools
A=${AREA:-$(python $P/map_area.py $M)}
python $P/make_ground_glb.py Docs/LevelData/MapAssets/$M/background/ground_top.png Assets/Art/$M/background/background_no_wall_$NN.glb --area $A
python $P/make_ground_top.py Assets/Art/$M/background/background_no_wall_$NN.glb
python $P/detect_ground.py > /dev/null
python $P/layout_auto.py $M "$@"
