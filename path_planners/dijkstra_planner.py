"""
Dijkstra Path Planning Algorithm
"""
import time
import heapq
import numpy as np
from typing import List, Tuple
from .base_planner import BasePlanner


class DijkstraPlanner(BasePlanner):
    """Dijkstra    (A*  heuristic)"""

    def __init__(self):
        super().__init__("Dijkstra")

    def plan(self,
             start: Tuple[float, float],
             goal: Tuple[float, float],
             occupancy_grid: np.ndarray,
             resolution: float = 0.05,
             origin_x: float = 0.0,
             origin_y: float = 0.0) -> List[Tuple[float, float]]:
        """Dijkstra path planning"""
        start_time = time.time()

        start_grid = self.world_to_grid(start[0], start[1], origin_x, origin_y, resolution)
        goal_grid = self.world_to_grid(goal[0], goal[1], origin_x, origin_y, resolution)

        if not self.is_valid(start_grid[0], start_grid[1], occupancy_grid, inflation_radius=0):
            print(f" Start position {start} is not valid!")
            return []

        if not self.is_valid(goal_grid[0], goal_grid[1], occupancy_grid, inflation_radius=0):
            print(f" Goal position {goal} is not valid!")
            return []

        open_set = []  # Priority queue: (distance, counter, node)
        heapq.heappush(open_set, (0, 0, start_grid))

        came_from = {}
        distance = {start_grid: 0}
        visited = set()

        counter = 0
        self.nodes_explored = 0

        while open_set:
            current_dist, _, current = heapq.heappop(open_set)

            if current in visited:
                continue

            visited.add(current)
            self.nodes_explored += 1

            if current == goal_grid:
                path = self._reconstruct_path(came_from, current)
                world_path = [
                    self.grid_to_world(gx, gy, origin_x, origin_y, resolution)
                    for gx, gy in path
                ]
                self.planning_time = time.time() - start_time
                print(f" Dijkstra  : {len(world_path)} waypoints, "
                      f"{self.nodes_explored} nodes explored, "
                      f"{self.planning_time:.3f}s")
                return world_path

            for neighbor in self.get_neighbors(current[0], current[1]):
                if neighbor in visited:
                    continue

                if not self.is_valid(neighbor[0], neighbor[1], occupancy_grid):
                    continue

                tentative_distance = distance[current] + self._distance(current, neighbor)

                if neighbor not in distance or tentative_distance < distance[neighbor]:
                    came_from[neighbor] = current
                    distance[neighbor] = tentative_distance

                    counter += 1
                    heapq.heappush(open_set, (tentative_distance, counter, neighbor))

        self.planning_time = time.time() - start_time
        print(f" Dijkstra   ! {self.nodes_explored} nodes explored")
        return []

    def _distance(self, node1: Tuple[int, int], node2: Tuple[int, int]) -> float:
        """Euclidean distance"""
        dx = node1[0] - node2[0]
        dy = node1[1] - node2[1]
        return np.sqrt(dx * dx + dy * dy)

    def _reconstruct_path(self, came_from: dict,
                          current: Tuple[int, int]) -> List[Tuple[int, int]]:
        """ """
        path = [current]
        while current in came_from:
            current = came_from[current]
            path.append(current)
        path.reverse()
        return path
