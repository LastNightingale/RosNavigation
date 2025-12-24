#!/bin/bash
set -e  #   
echo "========================================="
echo "   ROS2  Unity SLAM"
echo "========================================="
echo ""
if [ -f /etc/os-release ]; then
    . /etc/os-release
    echo ": $PRETTY_NAME"
    UBUNTU_CODENAME=$VERSION_CODENAME
else
    echo ":     Ubuntu"
    exit 1
fi
case $UBUNTU_CODENAME in
    focal)
        ROS_DISTRO="foxy"
        echo " : ROS2 Foxy ( Ubuntu 20.04)"
        ;;
    jammy)
        ROS_DISTRO="humble"
        echo " : ROS2 Humble ( Ubuntu 22.04)"
        ;;
    noble)
        ROS_DISTRO="jazzy"
        echo " : ROS2 Jazzy ( Ubuntu 24.04)"
        ;;
    *)
        echo ":   Ubuntu: $UBUNTU_CODENAME"
        echo ": focal (20.04), jammy (22.04), noble (24.04)"
        exit 1
        ;;
esac
echo ""
read -p " ? (y/n): " -n 1 -r
echo
if [[ ! $REPLY =~ ^[Yy]$ ]]; then
    echo " "
    exit 0
fi
echo ""
echo " 1/6:  ..."
sudo apt update
sudo apt install -y software-properties-common curl gnupg lsb-release
echo ""
echo " 2/6:  GPG  ROS2..."
sudo curl -sSL https://raw.githubusercontent.com/ros/rosdistro/master/ros.key -o /usr/share/keyrings/ros-archive-keyring.gpg
echo ""
echo " 3/6:  ROS2 repository..."
echo "deb [arch=$(dpkg --print-architecture) signed-by=/usr/share/keyrings/ros-archive-keyring.gpg] http://packages.ros.org/ros2/ubuntu $UBUNTU_CODENAME main" | sudo tee /etc/apt/sources.list.d/ros2.list > /dev/null
echo ""
echo " 4/6:   ..."
sudo apt update
echo ""
echo " 5/6:  ROS2 $ROS_DISTRO (   5-10 )..."
sudo apt install -y ros-$ROS_DISTRO-desktop
echo ""
echo " 6/6:  ROSBridge Suite..."
sudo apt install -y ros-$ROS_DISTRO-rosbridge-suite
echo ""
echo " ..."
if ! grep -q "source /opt/ros/$ROS_DISTRO/setup.bash" ~/.bashrc; then
    echo "source /opt/ros/$ROS_DISTRO/setup.bash" >> ~/.bashrc
    echo " source   ~/.bashrc"
fi
source /opt/ros/$ROS_DISTRO/setup.bash
echo ""
echo "========================================="
echo "   ROS2 $ROS_DISTRO  !"
echo "========================================="
echo ""
echo " ROS2:"
ros2 --version
echo ""
echo " :"
ros2 topic list 2>/dev/null || echo "(  -  )"
echo ""
echo "========================================="
echo " :"
echo "1.     "
echo "2. : bash start_rosbridge.sh"
echo "3.  Unity (. QUICKSTART.md)"
echo "========================================="
