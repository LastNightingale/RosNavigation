"""
    path planning 
"""
from abc import ABC, abstractmethod
from typing import List, Tuple
import numpy as np


class BasePlanner(ABC):
    """   path planners"""

    def __init__(self, name: str):
        self.name = name
        self.planning_time = 0.0
        self.nodes_explored = 0

    @abstractmethod
    def plan(self,
             start: Tuple[float, float],
             goal: Tuple[float, float],
             occupancy_grid: np.ndarray,
             resolution: float = 0.05,
             origin_x: float = 0.0,
             origin_y: float = 0.0) -> List[Tuple[float, float]]:
        """
           start  goal

        Args:
            start: (x, y)    
            goal: (x, y)    
            occupancy_grid: 2D numpy array  (0=free, 100=occupied, -1=unknown)
            resolution:     
            origin_x: X  origin 
            origin_y: Y  origin 

        Returns:
            List of waypoints [(x1, y1), (x2, y2), ...]  
        """
        pass

    def world_to_grid(self, x: float, y: float,
                      origin_x: float, origin_y: float,
                      resolution: float) -> Tuple[int, int]:
        """ world coordinates  grid indices

        :  grid_to_world:
          - ROS X = origin_x + grid_y * res  grid_y = (ROS X - origin_x) / res
          - ROS Y = origin_y - grid_x * res  grid_x = (origin_y - ROS Y) / res
        """
        grid_x = int((origin_y - y) / resolution)  #  ROS Y  grid_x ( !)
        grid_y = int((x - origin_x) / resolution)  #  ROS X  grid_y
        return grid_x, grid_y

    def grid_to_world(self, grid_x: int, grid_y: int,
                      origin_x: float, origin_y: float,
                      resolution: float) -> Tuple[float, float]:
        """ grid indices  world coordinates

        : Unity    loop (x, y) :
          - x  Unity X ()  ROS Y (,  ROS Y = -Unity X)
          - y  Unity Z ()  ROS X (,  ROS X = Unity Z)
        """
        x = origin_x + (grid_y + 0.5) * resolution  #  grid_y  ROS X ()
        y = origin_y - (grid_x + 0.5) * resolution  #  grid_x  ROS Y (!)
        return x, y

    def is_valid(self, grid_x: int, grid_y: int,
                 occupancy_grid: np.ndarray, inflation_radius: int = 2) -> bool:
        """
            (    occupied)

        Args:
            inflation_radius:        occupied
                             (    ).   2  (10  resolution=0.05).
        """
        height, width = occupancy_grid.shape

        if grid_x < 0 or grid_x >= width or grid_y < 0 or grid_y >= height:
            return False

        cell_value = occupancy_grid[grid_y, grid_x]
        if cell_value >= 50:
            print(f"   Grid({grid_x}, {grid_y}) OCCUPIED! value={cell_value}, inflation={inflation_radius}")
            return False

        for dx in range(-inflation_radius, inflation_radius + 1):
            for dy in range(-inflation_radius, inflation_radius + 1):
                check_x = grid_x + dx
                check_y = grid_y + dy

                if check_x < 0 or check_x >= width or check_y < 0 or check_y >= height:
                    continue

                if occupancy_grid[check_y, check_x] >= 50:
                    return False

        return True

    def get_neighbors(self, grid_x: int, grid_y: int) -> List[Tuple[int, int]]:
        """   (8-connectivity)"""
        neighbors = []
        for dx in [-1, 0, 1]:
            for dy in [-1, 0, 1]:
                if dx == 0 and dy == 0:
                    continue
                neighbors.append((grid_x + dx, grid_y + dy))
        return neighbors

    def get_metrics(self) -> dict:
        """  """
        return {
            'algorithm': self.name,
            'planning_time': self.planning_time,
            'nodes_explored': self.nodes_explored
        }

    def simplify_path(self, path: List[Tuple[float, float]],
                      tolerance: float = 0.1) -> List[Tuple[float, float]]:
        """
            waypoints   

        Args:
            path:  
            tolerance:      ()

        Returns:
             
        """
        if len(path) <= 2:
            return path

        simplified = [path[0]]  #    waypoint

        for i in range(1, len(path) - 1):
            prev = simplified[-1]
            current = path[i]
            next_point = path[i + 1]

            dist = self._point_to_line_distance(current, prev, next_point)

            if dist > tolerance:
                simplified.append(current)

        simplified.append(path[-1])  #    waypoint

        return simplified

    def _point_to_line_distance(self, point: Tuple[float, float],
                                 line_start: Tuple[float, float],
                                 line_end: Tuple[float, float]) -> float:
        """     """
        import numpy as np

        line_vec = np.array([line_end[0] - line_start[0],
                            line_end[1] - line_start[1]])
        point_vec = np.array([point[0] - line_start[0],
                             point[1] - line_start[1]])

        line_len = np.linalg.norm(line_vec)
        if line_len < 0.001:
            return np.linalg.norm(point_vec)

        line_unitvec = line_vec / line_len

        proj_length = np.dot(point_vec, line_unitvec)
        proj_length = max(0, min(line_len, proj_length))  #  

        proj_point = line_start + line_unitvec * proj_length

        return np.linalg.norm(np.array(point) - proj_point)

    @staticmethod
    def bresenham_line(x0: int, y0: int, x1: int, y1: int) -> List[Tuple[int, int]]:
        """
                

        Args:
            x0, y0:   (grid indices)
            x1, y1:   (grid indices)

        Returns:
            List[(grid_x, grid_y), ...]    
        """
        points = []
        dx = abs(x1 - x0)
        dy = abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx - dy

        x, y = x0, y0

        while True:
            points.append((x, y))

            if x == x1 and y == y1:
                break

            e2 = 2 * err
            if e2 > -dy:
                err -= dy
                x += sx
            if e2 < dx:
                err += dx
                y += sy

        return points

    def can_see(self, point_a: Tuple[float, float], point_b: Tuple[float, float],
                occupancy_grid: np.ndarray, resolution: float,
                origin_x: float, origin_y: float, inflation_radius: int = 2) -> bool:
        """
           '     
         raycast  occupancy grid   
        :      inflation_radius   

        Args:
            point_a: (x, y)    world 
            point_b: (x, y)    world 
            occupancy_grid: 2D  
            resolution:  
            origin_x, origin_y: origin 
            inflation_radius:     ()
                               2 = 10  resolution=0.05

        Returns:
            True   , False   
        """
        ax, ay = self.world_to_grid(point_a[0], point_a[1], origin_x, origin_y, resolution)
        bx, by = self.world_to_grid(point_b[0], point_b[1], origin_x, origin_y, resolution)

        line_cells = self.bresenham_line(ax, ay, bx, by)

        height, width = occupancy_grid.shape

        for gx, gy in line_cells:
            for dx in range(-inflation_radius, inflation_radius + 1):
                for dy in range(-inflation_radius, inflation_radius + 1):
                    check_x = gx + dx
                    check_y = gy + dy

                    if check_x < 0 or check_x >= width or check_y < 0 or check_y >= height:
                        continue  #     (FailFast)

                    if occupancy_grid[check_y, check_x] >= 50:  # Occupied!
                        return False  #      

        return True  #     

    def line_of_sight_simplify(self, path: List[Tuple[float, float]],
                                occupancy_grid: np.ndarray,
                                resolution: float,
                                origin_x: float,
                                origin_y: float,
                                max_segment_distance: float = 2.0) -> List[Tuple[float, float]]:
        """
           line-of-sight    
             '   
           waypoints     

        Args:
            path:   [(x, y), ...]
            occupancy_grid:  
            resolution:  
            origin_x, origin_y: Origin 
            max_segment_distance:    waypoints ()
                                   2.0   

        Returns:
                 waypoints
        """
        if len(path) <= 2:
            return path  #    

        simplified = [path[0]]  #    
        current_idx = 0

        while current_idx < len(path) - 1:
            farthest_idx = current_idx + 1

            for i in range(len(path) - 1, current_idx, -1):
                dist = np.sqrt((path[i][0] - path[current_idx][0])**2 +
                              (path[i][1] - path[current_idx][1])**2)

                if (dist <= max_segment_distance and
                    self.can_see(path[current_idx], path[i],
                               occupancy_grid, resolution, origin_x, origin_y)):
                    farthest_idx = i
                    break

            if farthest_idx < len(path):
                simplified.append(path[farthest_idx])
                current_idx = farthest_idx
            else:
                break

        if simplified[-1] != path[-1]:
            simplified.append(path[-1])

        return simplified

    def add_corner_waypoints(self, simplified_path: List[Tuple[float, float]],
                            original_path: List[Tuple[float, float]],
                            sharp_angle_threshold: float = 45.0,
                            corner_density: float = 0.3,
                            corner_radius: float = 0.8) -> List[Tuple[float, float]]:
        """
          waypoints      

        Args:
            simplified_path:    line-of-sight
            original_path:    A*
            sharp_angle_threshold:  ()     (  45)
            corner_density:          (0.0-1.0)
            corner_radius:  ()      waypoints (  0.8)

        Returns:
               waypoints  
        """
        if len(simplified_path) <= 2:
            return simplified_path  #  

        enhanced_path = [simplified_path[0]]

        for i in range(1, len(simplified_path) - 1):
            prev_point = simplified_path[i - 1]
            curr_point = simplified_path[i]
            next_point = simplified_path[i + 1]

            vec1_x = curr_point[0] - prev_point[0]
            vec1_y = curr_point[1] - prev_point[1]
            vec2_x = next_point[0] - curr_point[0]
            vec2_y = next_point[1] - curr_point[1]

            len1 = np.sqrt(vec1_x**2 + vec1_y**2)
            len2 = np.sqrt(vec2_x**2 + vec2_y**2)

            if len1 < 0.001 or len2 < 0.001:
                enhanced_path.append(curr_point)
                continue

            vec1_x, vec1_y = vec1_x / len1, vec1_y / len1
            vec2_x, vec2_y = vec2_x / len2, vec2_y / len2

            dot_product = vec1_x * vec2_x + vec1_y * vec2_y
            dot_product = max(-1.0, min(1.0, dot_product))  #   acos
            angle_rad = np.arccos(dot_product)
            angle_deg = np.degrees(angle_rad)

            if angle_deg > sharp_angle_threshold:
                curr_idx = self._find_closest_point_index(curr_point, original_path)

                corner_points = []
                for j, point in enumerate(original_path):
                    dist = np.sqrt((point[0] - curr_point[0])**2 + (point[1] - curr_point[1])**2)
                    if dist <= corner_radius and j != curr_idx:  #      curr 
                        corner_points.append((j, point, dist))

                corner_points.sort(key=lambda x: x[0])

                step = max(1, int(1.0 / corner_density)) if corner_density > 0 else len(corner_points)
                for i, (idx, point, dist) in enumerate(corner_points):
                    if i % step == 0:
                        enhanced_path.append(point)

            enhanced_path.append(curr_point)

        enhanced_path.append(simplified_path[-1])

        return enhanced_path

    def _find_closest_point_index(self, point: Tuple[float, float],
                                   path: List[Tuple[float, float]]) -> int:
        """     """
        min_dist = float('inf')
        min_idx = 0

        for i, p in enumerate(path):
            dist = (p[0] - point[0])**2 + (p[1] - point[1])**2
            if dist < min_dist:
                min_dist = dist
                min_idx = i

        return min_idx

    def validate_waypoints(self, waypoints: List[Tuple[float, float]],
                          occupancy_grid: np.ndarray,
                          resolution: float,
                          origin_x: float,
                          origin_y: float,
                          safety_radius: int = 3) -> List[Tuple[float, float]]:
        """
         waypoints -      

        Args:
            waypoints:  waypoints  
            occupancy_grid:  
            resolution:  
            origin_x, origin_y: Origin 
            safety_radius:   (   waypoint)
                            3 = 15  resolution=0.05

        Returns:
              waypoints ( )
        """
        valid_waypoints = [waypoints[0]]  #     (start)

        for i in range(1, len(waypoints) - 1):  #  start  goal
            wx, wy = waypoints[i]

            gx, gy = self.world_to_grid(wx, wy, origin_x, origin_y, resolution)

            is_safe = True
            for dx in range(-safety_radius, safety_radius + 1):
                for dy in range(-safety_radius, safety_radius + 1):
                    check_x = gx + dx
                    check_y = gy + dy

                    if (0 <= check_y < occupancy_grid.shape[0] and
                        0 <= check_x < occupancy_grid.shape[1]):
                        if occupancy_grid[check_y, check_x] >= 50:  # Occupied!
                            is_safe = False
                            break

                if not is_safe:
                    break

            if is_safe:
                valid_waypoints.append(waypoints[i])
            else:
                print(f"       waypoint: ({wx:.3f}, {wy:.3f}) -    ")

        valid_waypoints.append(waypoints[-1])

        return valid_waypoints
