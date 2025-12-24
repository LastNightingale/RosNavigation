#!/bin/bash

echo "========================================="
echo "  Activating Nav2 Lifecycle Nodes"
echo "========================================="
echo ""

source /opt/ros/jazzy/setup.bash
export ROS_DOMAIN_ID=0
unset ROS_LOCALHOST_ONLY

nodes=(
    "controller_server"
    "smoother_server"
    "planner_server"
    "behavior_server"
    "bt_navigator"
    "waypoint_follower"
    "velocity_smoother"
    "collision_monitor"
)

activate_node() {
    local node=$1
    echo "--------------------"
    echo "Processing: /$node"
    echo "--------------------"

    state=$(ros2 lifecycle get /$node 2>&1 | grep -oP '^\w+')
    echo "Current state: $state"

    if [ "$state" = "unconfigured" ]; then
        echo "Configuring..."
        ros2 lifecycle set /$node configure
        sleep 1
        state=$(ros2 lifecycle get /$node 2>&1 | grep -oP '^\w+')
        echo "New state: $state"
    fi

    if [ "$state" = "inactive" ]; then
        echo "Activating..."
        ros2 lifecycle set /$node activate
        sleep 1
        state=$(ros2 lifecycle get /$node 2>&1 | grep -oP '^\w+')
        echo "New state: $state"
    fi

    if [ "$state" = "active" ]; then
        echo "/$node - ACTIVE"
    else
        echo "/$node - ERROR (state: $state)"
    fi
    echo ""
}

for node in "${nodes[@]}"; do
    activate_node "$node"
done

echo "========================================="
echo "  Checking Action Servers"
echo "========================================="
echo ""
echo "Available action servers:"
ros2 action list

echo ""
echo "========================================="
echo "  Done!"
echo "========================================="
