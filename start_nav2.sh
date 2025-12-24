#!/bin/bash

echo "Starting Nav2 Navigation Stack..."

if [ -f "$(pwd)/fastdds_no_shm.xml" ]; then
    export FASTRTPS_DEFAULT_PROFILES_FILE="$(pwd)/fastdds_no_shm.xml"
    echo "FastDDS: using UDP transport"
fi

NAV2_PARAMS="$(pwd)/nav2_params.yaml"

if [ ! -f "$NAV2_PARAMS" ]; then
    echo "nav2_params.yaml not found!"
    exit 1
fi

echo "Parameters: $NAV2_PARAMS"

ros2 launch nav2_bringup navigation_launch.py \
    params_file:="$NAV2_PARAMS" \
    use_sim_time:=false
