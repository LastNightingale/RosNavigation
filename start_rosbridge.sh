#!/bin/bash
echo "========================================="
echo "   ROSBridge  Unity SLAM"
echo "========================================="
echo ""
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color
ROS_DISTRO=""
if [ -d "/opt/ros" ]; then
    for distro in jazzy humble iron foxy galactic rolling; do
        if [ -f "/opt/ros/$distro/setup.bash" ]; then
            ROS_DISTRO=$distro
            break
        fi
    done
fi
if [ -z "$ROS_DISTRO" ]; then
    echo -e "${RED} ROS2  !${NC}"
    echo " ROS2: https://docs.ros.org/en/humble/Installation.html"
    echo " : bash install_ros2.sh"
    exit 1
fi
echo -e "${GREEN}${NC}  ROS2 $ROS_DISTRO"
source /opt/ros/$ROS_DISTRO/setup.bash
if ! ros2 pkg list 2>/dev/null | grep -q "rosbridge_server"; then
    echo -e "${YELLOW}${NC}  rosbridge_suite  . ..."
    sudo apt update
    sudo apt install -y ros-$ROS_DISTRO-rosbridge-suite
    if [ $? -eq 0 ]; then
        echo -e "${GREEN}${NC} rosbridge_suite "
    else
        echo -e "${RED}   rosbridge_suite${NC}"
        exit 1
    fi
else
    echo -e "${GREEN}${NC} rosbridge_suite "
fi
if command -v lsof >/dev/null 2>&1; then
    if lsof -Pi :9090 -sTCP:LISTEN -t >/dev/null 2>&1; then
        echo -e "${YELLOW}${NC}   9090  !"
        echo "   ..."
        sudo kill -9 $(lsof -t -i:9090) 2>/dev/null
        sleep 1
    fi
fi
echo ""
echo -e "${GREEN}=========================================${NC}"
echo -e "${GREEN}   ROSBridge   9090${NC}"
echo -e "${GREEN}  ROS2 Distro: $ROS_DISTRO${NC}"
echo -e "${GREEN}=========================================${NC}"
echo ""
echo "   Unity!"
echo ""
echo "      :"
echo "  source /opt/ros/$ROS_DISTRO/setup.bash"
echo "  ros2 topic list"
echo ""
echo "   Ctrl+C"
echo ""
if [ "$ROS_DISTRO" = "jazzy" ]; then
    echo "    Jazzy ( )..."
    echo " ROSBridge    ..."
    ros2 run rosbridge_server rosbridge_websocket &
    ROS_PID=$!
    sleep 2
    ros2 run rosapi rosapi_node &
    ROSAPI_PID=$!
    echo ""
    echo "[INFO] ROSBridge WebSocket server started on port 9090 (default)"
    echo "[INFO] Process IDs: rosbridge_websocket=$ROS_PID, rosapi=$ROSAPI_PID"
    echo ""
    trap "echo 'Stopping...'; kill $ROS_PID $ROSAPI_PID 2>/dev/null; exit 0" INT TERM
    wait
else
    ros2 launch rosbridge_server rosbridge_websocket_launch.xml
fi
