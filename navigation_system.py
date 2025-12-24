"""
     Unity + ROS2
 path planning   waypoint follower
"""
import time
import numpy as np
import roslibpy
from path_planners import AStarPlanner, DijkstraPlanner
import math
import queue


class NavigationSystem:
    """  """

    def __init__(self, ros_host='localhost', ros_port=9090):
        """
        Args:
            ros_host: IP  ROSBridge server ( localhost)
            ros_port:  ROSBridge ( 9090)
        """
        print("  Navigation System...")

        self.client = roslibpy.Ros(host=ros_host, port=ros_port)
        self.client.run()

        if self.client.is_connected:
            print(f"   ROS  {ros_host}:{ros_port}")
        else:
            print(f"     ROS!")
            return

        self.map_subscriber = roslibpy.Topic(
            self.client, '/map', 'nav_msgs/OccupancyGrid'
        )

        self.cmd_vel_publisher = roslibpy.Topic(
            self.client, '/cmd_vel', 'geometry_msgs/Twist'
        )

        self.path_publisher = roslibpy.Topic(
            self.client, '/plan', 'nav_msgs/Path'
        )

        self.goal_publisher = roslibpy.Topic(
            self.client, '/goal_pose', 'geometry_msgs/PoseStamped'
        )

        self.waypoint_index_publisher = roslibpy.Topic(
            self.client, '/current_waypoint_index', 'std_msgs/Int32'
        )

        print("   Advertising publishers...")
        self.cmd_vel_publisher.advertise()
        self.path_publisher.advertise()
        self.goal_publisher.advertise()
        self.waypoint_index_publisher.advertise()
        print("   Publishers advertised!")

        self.map_data = None
        self.map_width = 0
        self.map_height = 0
        self.map_resolution = 0.05
        self.map_origin_x = 0.0
        self.map_origin_y = 0.0

        self.planners = {
            'astar': AStarPlanner(),
            'dijkstra': DijkstraPlanner()
        }

        self.robot_x_ros = 0.0
        self.robot_y_ros = 0.0
        self.robot_theta_ros = 0.0

        self.robot_x = 0.0
        self.robot_y = 0.0
        self.robot_theta = 0.0

        self.odom_subscriber = roslibpy.Topic(
            self.client, '/odom', 'nav_msgs/Odometry'
        )
        self.odom_subscriber.subscribe(self._odom_callback)

        print("  !")

    def _odom_callback(self, message):
        """     odom"""
        ros_x = message['pose']['pose']['position']['x']
        ros_y = message['pose']['pose']['position']['y']

        self.robot_x_ros = ros_x
        self.robot_y_ros = ros_y

        self.robot_x = -ros_y  # Unity X = -ROS Y 
        self.robot_y = ros_x   # Unity Z = ROS X (   !)

        q = message['pose']['pose']['orientation']
        siny_cosp = 2 * (q['w'] * q['z'] + q['x'] * q['y'])
        cosy_cosp = 1 - 2 * (q['y'] * q['y'] + q['z'] * q['z'])
        ros_theta = math.atan2(siny_cosp, cosy_cosp)

        self.robot_theta_ros = ros_theta
        self.robot_theta = ros_theta  #   - Unity  ROS yaw 

    def load_map(self, timeout=5.0):
        """   /map topic"""
        print("    /map...")

        map_received = False

        def map_callback(message):
            nonlocal map_received
            self.map_width = message['info']['width']
            self.map_height = message['info']['height']
            self.map_resolution = message['info']['resolution']

            self.map_origin_x = message['info']['origin']['position']['x']
            self.map_origin_y = message['info']['origin']['position']['y']

            data = message['data']
            self.map_data = np.array(data, dtype=np.int8).reshape(
                (self.map_height, self.map_width)
            )

            map_received = True
            print(f"  : {self.map_width}x{self.map_height}, "
                  f"resolution={self.map_resolution}m")
            print(f"  Map origin (ROS): ({self.map_origin_x:.2f}, {self.map_origin_y:.2f})")

        self.map_subscriber.subscribe(map_callback)

        start_time = time.time()
        while not map_received and (time.time() - start_time) < timeout:
            time.sleep(0.1)

        self.map_subscriber.unsubscribe()

        if not map_received:
            print(f"      {timeout}s")
            return False

        self._debug_print_occupied_cells()

        return True

    def _debug_print_occupied_cells(self, max_cells=50):
        """
        DEBUG:   occupied     Unity

        Args:
            max_cells:     
        """
        if self.map_data is None:
            return

        print(f"\n DEBUG: Occupied cells (Python perspective):")
        print(f"Map size: {self.map_width}x{self.map_height}, resolution={self.map_resolution}m")
        print(f"Origin (ROS): ({self.map_origin_x:.2f}, {self.map_origin_y:.2f})")

        occupied_cells = []
        for grid_y in range(self.map_height):
            for grid_x in range(self.map_width):
                if self.map_data[grid_y, grid_x] >= 50:  # Occupied threshold
                    ros_x = self.map_origin_x + (grid_y + 0.5) * self.map_resolution  #  grid_y  ROS X ()
                    ros_y = self.map_origin_y - (grid_x + 0.5) * self.map_resolution  #  grid_x  ROS Y (!)

                    unity_x = -ros_y  # Unity X = -ROS Y
                    unity_z = ros_x   # Unity Z = ROS X

                    occupied_cells.append({
                        'grid': (grid_x, grid_y),
                        'ros': (ros_x, ros_y),
                        'unity': (unity_x, unity_z),
                        'value': int(self.map_data[grid_y, grid_x])
                    })

        total = len(occupied_cells)
        print(f"Total occupied cells: {total}")
        print(f"\nFirst {min(max_cells, total)} occupied cells:")
        print(f"{'Grid (x,y)':<15} {'ROS (x,y)':<20} {'Unity (x,z)':<20} {'Value':<6}")
        print("-" * 70)

        for cell in occupied_cells[:max_cells]:
            grid_str = f"({cell['grid'][0]:3d},{cell['grid'][1]:3d})"
            ros_str = f"({cell['ros'][0]:6.2f},{cell['ros'][1]:6.2f})"
            unity_str = f"({cell['unity'][0]:6.2f},{cell['unity'][1]:6.2f})"
            print(f"{grid_str:<15} {ros_str:<20} {unity_str:<20} {cell['value']:<6}")

        if total > max_cells:
            print(f"... and {total - max_cells} more")
        print("")

    def plan_path(self, goal_x, goal_y, algorithm='astar'):
        """
              

        Args:
            goal_x: X   ( )
            goal_y: Y   ( )
            algorithm: 'astar'  'dijkstra'

        Returns:
            List of waypoints [(x1, y1), (x2, y2), ...]
        """
        if self.map_data is None:
            print("   !   load_map()")
            return []

        goal_x_ros = goal_y   # ROS X = Unity Z ( !)
        goal_y_ros = -goal_x  # ROS Y = -Unity X

        print(f"\n  :")
        print(f"  Start (ROS): ({self.robot_x_ros:.2f}, {self.robot_y_ros:.2f})")
        print(f"  Goal (ROS):  ({goal_x_ros:.2f}, {goal_y_ros:.2f})")
        print(f"  Start (Unity): ({self.robot_x:.2f}, {self.robot_y:.2f})")
        print(f"  Goal (Unity):  ({goal_x:.2f}, {goal_y:.2f})")
        print(f"  Map origin: ({self.map_origin_x:.2f}, {self.map_origin_y:.2f})")
        print(f"  Algorithm: {algorithm.upper()}")


        planner = self.planners.get(algorithm)
        if not planner:
            print(f"  : {algorithm}")
            return []

        path_ros = planner.plan(
            start=(self.robot_x_ros, self.robot_y_ros),
            goal=(goal_x_ros, goal_y_ros),
            occupancy_grid=self.map_data,
            resolution=self.map_resolution,
            origin_x=self.map_origin_x,
            origin_y=self.map_origin_y
        )

        if not path_ros:
            return []

        path_ros_simplified = planner.line_of_sight_simplify(
            path_ros,
            self.map_data,
            self.map_resolution,
            self.map_origin_x,
            self.map_origin_y,
            max_segment_distance=2.0  #  2  waypoints
        )

        reduction = (1 - len(path_ros_simplified) / len(path_ros)) * 100
        print(f"  Line-of-sight : {len(path_ros)}  {len(path_ros_simplified)} waypoints ({reduction:.1f}% )")

        path = []
        print(f"\n  waypoints ROS  Unity:")
        for i, (ros_x, ros_y) in enumerate(path_ros_simplified[:5]):  #   5
            unity_x = -ros_y  # Unity X = -ROS Y
            unity_y = ros_x   # Unity Z = ROS X (   !)
            path.append((unity_x, unity_y))
            if i < 5:
                print(f"   [{i}] ROS({ros_x:.3f}, {ros_y:.3f})  Unity({unity_x:.3f}, {unity_y:.3f})")

        for ros_x, ros_y in path_ros_simplified[5:]:
            unity_x = -ros_y
            unity_y = ros_x   #  !
            path.append((unity_x, unity_y))

        if path:
            metrics = planner.get_metrics()
            print(f"\n  !")
            print(f"  Waypoints: {len(path)}")
            print(f"  Planning time: {metrics['planning_time']:.3f}s")
            print(f"  Nodes explored: {metrics['nodes_explored']}")

            for i in range(3):
                self._publish_path(path_ros_simplified)
                time.sleep(0.1)
            print("     3 ")

        return path

    def _publish_path(self, path_ros):
        """
            /plan topic

        Args:
            path_ros: List of (x, y) tuples  ROS frame
        """
        if not path_ros:
            return

        poses = []
        for x, y in path_ros:
            pose_stamped = {
                'header': {
                    'frame_id': 'map',
                    'stamp': {
                        'secs': int(time.time()),
                        'nsecs': int((time.time() % 1) * 1e9)
                    }
                },
                'pose': {
                    'position': {
                        'x': x,
                        'y': y,
                        'z': 0.0
                    },
                    'orientation': {
                        'x': 0.0,
                        'y': 0.0,
                        'z': 0.0,
                        'w': 1.0
                    }
                }
            }
            poses.append(pose_stamped)

        path_msg = {
            'header': {
                'frame_id': 'map',
                'stamp': {
                    'secs': int(time.time()),
                    'nsecs': int((time.time() % 1) * 1e9)
                }
            },
            'poses': poses
        }

        self.path_publisher.publish(path_msg)
        print(f"      /plan ({len(poses)} poses)")

    def _publish_goal(self, goal_x_ros, goal_y_ros):
        """
            /goal_pose topic

        Args:
            goal_x_ros: X    ROS frame
            goal_y_ros: Y    ROS frame
        """
        goal_msg = {
            'header': {
                'frame_id': 'map',
                'stamp': {
                    'secs': int(time.time()),
                    'nsecs': int((time.time() % 1) * 1e9)
                }
            },
            'pose': {
                'position': {
                    'x': goal_x_ros,
                    'y': goal_y_ros,
                    'z': 0.0
                },
                'orientation': {
                    'x': 0.0,
                    'y': 0.0,
                    'z': 0.0,
                    'w': 1.0
                }
            }
        }

        self.goal_publisher.publish(goal_msg)
        print(f"      /goal_pose")

    def follow_path(self, waypoints, linear_speed=0.4, angular_speed=1.0):
        """
           waypoints

        Args:
            waypoints: List of (x, y) tuples
            linear_speed:   (/) -   
            angular_speed:   (/)
        """
        if not waypoints:
            print("  waypoints  !")
            return

        print(f"\n    {len(waypoints)} waypoints...")

        for i, (wx, wy) in enumerate(waypoints):
            print(f"\n{'='*60}")
            print(f" Waypoint {i + 1}/{len(waypoints)}")
            print(f"  Unity: ({wx:.2f}, {wy:.2f})")
            ros_x_target = wy    # ROS X = Unity Z ( !)
            ros_y_target = -wx   # ROS Y = -Unity X
            print(f"  ROS: ({ros_x_target:.2f}, {ros_y_target:.2f})")
            print(f"   : Unity ({self.robot_x:.2f}, {self.robot_y:.2f})")
            initial_dist = math.sqrt((wx - self.robot_x)**2 + (wy - self.robot_y)**2)
            print(f"   : {initial_dist:.3f}m")
            print(f"{'='*60}")

            self.waypoint_index_publisher.publish({'data': i})

            reached = self._move_to_waypoint(wx, wy, linear_speed, angular_speed)

            if not reached:
                print(f"    waypoint {i + 1}")
                break

        self.waypoint_index_publisher.publish({'data': len(waypoints)})

        self._stop()
        print("\n  !")

    def _move_to_waypoint(self, target_x, target_y, linear_speed, angular_speed, tolerance=0.05, timeout=180.0):
        """   waypoint"""

        start_time = time.time()
        last_distance = None
        stuck_counter = 0
        increasing_distance_counter = 0

        last_robot_x = self.robot_x
        last_robot_y = self.robot_y
        odom_stale_counter = 0

        while True:
            if time.time() - start_time > timeout:
                print(f"   Timeout!  waypoint")
                return True  #   

            if abs(self.robot_x - last_robot_x) < 0.001 and abs(self.robot_y - last_robot_y) < 0.001:
                odom_stale_counter += 1
                if odom_stale_counter == 10:  #      1 
                    print(f"   Odometry   (  lag)")
            else:
                odom_stale_counter = 0

            last_robot_x = self.robot_x
            last_robot_y = self.robot_y

            dx = target_x - self.robot_x
            dy = target_y - self.robot_y
            distance = math.sqrt(dx * dx + dy * dy)


            #     #  ( )
            #     #  waypoint

            last_distance = distance

            if int(time.time() - start_time) % 2 == 0:
                print(f"   Unity: ({self.robot_x:.2f}, {self.robot_y:.2f}) | ROS: ({self.robot_x_ros:.2f}, {self.robot_y_ros:.2f}) | Dist: {distance:.3f}m")

            if distance < tolerance:
                print(f"   ! Distance: {distance:.3f}m")
                return True

            target_angle = math.atan2(dx, dy)
            angle_diff = target_angle - self.robot_theta

            while angle_diff > math.pi:
                angle_diff -= 2 * math.pi
            while angle_diff < -math.pi:
                angle_diff += 2 * math.pi

            if abs(angle_diff) < 0.09:  # 5  ( 3)
                angle_diff = 0.0

            if abs(angle_diff) > 1.0:  #  60  -  !
                linear_x = 0.0
                angular_z = float(angular_speed * (1.0 if angle_diff > 0 else -1.0))
            else:
                speed_factor = max(0.3, 1.0 - abs(angle_diff) / math.pi)

                if distance < 0.2:  #  20  
                    distance_factor = max(0.3, distance / 0.2)  #  30%  100%
                    speed_factor *= distance_factor

                linear_x = float(linear_speed * speed_factor)
                angular_z = float(angular_speed * (1.0 if angle_diff > 0 else -1.0))

            if int(time.time() * 10) % 20 == 0:
                print(f"   Target=({target_x:.2f},{target_y:.2f}), dx={dx:.2f}, dy={dy:.2f}")
                print(f"   robot_theta={self.robot_theta:.2f}, target_angle={target_angle:.2f}, diff={angle_diff:.2f}")
                print(f"   linear_x={linear_x:.3f}, angular_z={angular_z:.3f}")

            twist = {
                'linear': {'x': linear_x, 'y': 0.0, 'z': 0.0},
                'angular': {'x': 0.0, 'y': 0.0, 'z': angular_z}
            }

            print(f"    /cmd_vel: linear={linear_x:.3f}, angular={angular_z:.3f}")
            self.cmd_vel_publisher.publish(roslibpy.Message(twist))
            print(f"   /cmd_vel ")
            time.sleep(0.1)

    def _stop(self):
        """ """
        twist = {
            'linear': {'x': 0.0, 'y': 0.0, 'z': 0.0},
            'angular': {'x': 0.0, 'y': 0.0, 'z': 0.0}
        }
        self.cmd_vel_publisher.publish(roslibpy.Message(twist))

    def disconnect(self):
        """  ROS"""
        self._stop()
        self.client.terminate()
        print("\n   ROS")


if __name__ == "__main__":
    print("=" * 60)
    print(" ")
    print("=" * 60)

    nav = NavigationSystem()

    if nav.load_map():
        print("\n   ...")
        time.sleep(2)

        print(f"  ROS : ({nav.robot_x_ros:.2f}, {nav.robot_y_ros:.2f})")
        print(f"  Unity : ({nav.robot_x:.2f}, {nav.robot_y:.2f})")

        goal_queue = queue.Queue()

        def goal_callback(message):
            """
            Callback   WebSocket !
                     
            """
            try:
                goal_x_ros = message['pose']['position']['x']
                goal_y_ros = message['pose']['position']['y']

                goal_x_unity = -goal_y_ros
                goal_y_unity = goal_x_ros

                goal_queue.put({
                    'x': goal_x_unity,
                    'y': goal_y_unity,
                    'ros_x': goal_x_ros,
                    'ros_y': goal_y_ros
                })

                print(f"\n    Unity: ({goal_x_unity:.2f}, {goal_y_unity:.2f})")
                print(f"       ...")

            except Exception as e:
                print(f"   goal_callback: {e}")

        goal_subscriber = roslibpy.Topic(
            nav.client, '/goal_pose', 'geometry_msgs/PoseStamped'
        )
        goal_subscriber.subscribe(goal_callback)

        print("\n" + "=" * 60)
        print("     UNITY")
        print("=" * 60)
        print("\n        Unity")
        print("      ")
        print("\n   Ctrl+C  \n")

        try:
            while True:
                try:
                    goal_data = goal_queue.get(timeout=0.1)

                    print("\n" + "=" * 60)
                    print(f"    ({goal_data['x']:.2f}, {goal_data['y']:.2f})")
                    print(f"   ROS : ({goal_data['ros_x']:.2f}, {goal_data['ros_y']:.2f})")
                    print("=" * 60)

                    path = nav.plan_path(goal_data['x'], goal_data['y'], algorithm='astar')

                    if path:
                        print("  ,  ...")
                        nav.follow_path(path)
                        print("  !")
                    else:
                        print("   !")

                except queue.Empty:
                    pass

        except KeyboardInterrupt:
            print("\n  ...")

    nav.disconnect()
