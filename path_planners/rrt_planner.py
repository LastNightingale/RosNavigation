"""
RRT (Rapidly-exploring Random Tree) Path Planning Algorithm
Проста реалізація для демонстрації
"""
import time
import random
import numpy as np
from typing import List, Tuple, Optional
from .base_planner import BasePlanner


class RRTPlanner(BasePlanner):
    """RRT алгоритм планування шляху"""

    def __init__(self, max_iterations=5000, step_size=10):
        super().__init__("RRT")
        self.max_iterations = max_iterations
        self.step_size = step_size  # В grid cells

    def plan(self,
             start: Tuple[float, float],
             goal: Tuple[float, float],
             occupancy_grid: np.ndarray,
             resolution: float = 0.05,
             origin_x: float = 0.0,
             origin_y: float = 0.0) -> List[Tuple[float, float]]:
        """RRT path planning"""
        start_time = time.time()
        height, width = occupancy_grid.shape

        # Конвертуємо в grid
        start_grid = self.world_to_grid(start[0], start[1], origin_x, origin_y, resolution)
        goal_grid = self.world_to_grid(goal[0], goal[1], origin_x, origin_y, resolution)

        if not self.is_valid(start_grid[0], start_grid[1], occupancy_grid):
            print(f"❌ Start position invalid!")
            return []

        if not self.is_valid(goal_grid[0], goal_grid[1], occupancy_grid):
            print(f"❌ Goal position invalid!")
            return []

        # RRT tree: node -> parent
        tree = {start_grid: None}
        self.nodes_explored = 0

        for i in range(self.max_iterations):
            # 1. Sample random point (з bias до goal)
            if random.random() < 0.1:  # 10% шанс семплувати goal
                random_point = goal_grid
            else:
                random_point = (random.randint(0, width - 1),
                              random.randint(0, height - 1))

            # 2. Знайти найближчий node в дереві
            nearest = self._find_nearest(random_point, tree.keys())

            # 3. Створити новий node в напрямку random_point
            new_node = self._steer(nearest, random_point)

            # 4. Перевірити чи можна додати (collision-free)
            if self._is_collision_free(nearest, new_node, occupancy_grid):
                tree[new_node] = nearest
                self.nodes_explored += 1

                # 5. Перевірити чи досягли goal
                if self._distance_grid(new_node, goal_grid) < self.step_size:
                    # Додаємо goal до дерева
                    tree[goal_grid] = new_node

                    # Реконструюємо шлях
                    path = self._reconstruct_path(tree, goal_grid)
                    world_path = [
                        self.grid_to_world(gx, gy, origin_x, origin_y, resolution)
                        for gx, gy in path
                    ]

                    self.planning_time = time.time() - start_time
                    print(f"✓ RRT знайшов шлях: {len(world_path)} waypoints, "
                          f"{self.nodes_explored} nodes, "
                          f"{self.planning_time:.3f}s")
                    return world_path

        # Не знайшли шлях
        self.planning_time = time.time() - start_time
        print(f"❌ RRT не знайшов шлях за {self.max_iterations} iterations")
        return []

    def _find_nearest(self, point: Tuple[int, int],
                     nodes: list) -> Tuple[int, int]:
        """Знаходить найближчий node в дереві"""
        min_dist = float('inf')
        nearest = None

        for node in nodes:
            dist = self._distance_grid(point, node)
            if dist < min_dist:
                min_dist = dist
                nearest = node

        return nearest

    def _steer(self, from_node: Tuple[int, int],
               to_point: Tuple[int, int]) -> Tuple[int, int]:
        """Створює новий node на відстані step_size від from_node до to_point"""
        dx = to_point[0] - from_node[0]
        dy = to_point[1] - from_node[1]
        dist = np.sqrt(dx * dx + dy * dy)

        if dist <= self.step_size:
            return to_point

        # Нормалізуємо напрямок
        ratio = self.step_size / dist
        new_x = int(from_node[0] + dx * ratio)
        new_y = int(from_node[1] + dy * ratio)

        return (new_x, new_y)

    def _is_collision_free(self, from_node: Tuple[int, int],
                          to_node: Tuple[int, int],
                          occupancy_grid: np.ndarray) -> bool:
        """Перевіряє чи лінія між nodes вільна від перешкод"""
        x0, y0 = from_node
        x1, y1 = to_node

        # Bresenham's line algorithm для перевірки всіх клітинок на лінії
        dx = abs(x1 - x0)
        dy = abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx - dy

        x, y = x0, y0

        while True:
            if not self.is_valid(x, y, occupancy_grid):
                return False

            if x == x1 and y == y1:
                break

            e2 = 2 * err
            if e2 > -dy:
                err -= dy
                x += sx
            if e2 < dx:
                err += dx
                y += sy

        return True

    def _distance_grid(self, node1: Tuple[int, int],
                      node2: Tuple[int, int]) -> float:
        """Euclidean distance в grid coordinates"""
        dx = node1[0] - node2[0]
        dy = node1[1] - node2[1]
        return np.sqrt(dx * dx + dy * dy)

    def _reconstruct_path(self, tree: dict,
                         goal: Tuple[int, int]) -> List[Tuple[int, int]]:
        """Реконструює шлях від start до goal"""
        path = [goal]
        current = goal
        visited = set()  # Захист від циклів
        max_iterations = 10000  # Захист від нескінченного циклу

        iterations = 0
        while current in tree and tree[current] is not None:
            if current in visited or iterations > max_iterations:
                print(f"⚠️ Виявлено цикл або занадто довгий шлях в RRT!")
                break

            visited.add(current)
            current = tree[current]
            path.append(current)
            iterations += 1

        path.reverse()
        return path
