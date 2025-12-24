using System;
using UnityEngine;

/// <summary>
///   ROS 
///   ROS2 message types
/// </summary>
namespace ROSMessages
{

    [Serializable]
    public class StringMsg
    {
        public string data;

        public StringMsg(string data = "")
        {
            this.data = data;
        }
    }

    [Serializable]
    public class Header
    {
        public Stamp stamp;
        public string frame_id;

        [Serializable]
        public class Stamp
        {
            public int sec;
            public uint nanosec;  // ROS2  uint  nanosec

            public static Stamp Now()
            {
                var epoch = new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc);
                var now = System.DateTime.UtcNow;
                var timeSpan = now - epoch;
                double totalSeconds = timeSpan.TotalSeconds;

                totalSeconds += 9.2;

                return new Stamp
                {
                    sec = (int)totalSeconds,
                    nanosec = (uint)((totalSeconds - (int)totalSeconds) * 1e9)
                };
            }
        }

        public Header(string frameId = "map")
        {
            this.stamp = Stamp.Now();
            this.frame_id = frameId;
        }
    }


    [Serializable]
    public class Point
    {
        public double x;
        public double y;
        public double z;

        public Point(double x = 0, double y = 0, double z = 0)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public Point(Vector3 vec)
        {
            this.x = vec.z;
            this.y = -vec.x;
            this.z = vec.y;
        }

        public Vector3 ToUnity()
        {
            return new Vector3((float)-y, (float)z, (float)x);
        }
    }

    [Serializable]
    public class Quaternion
    {
        public double x;
        public double y;
        public double z;
        public double w;

        public Quaternion(double x = 0, double y = 0, double z = 0, double w = 1)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public Quaternion(UnityEngine.Quaternion q)
        {
            this.x = q.z;
            this.y = -q.x;
            this.z = q.y;
            this.w = q.w;
        }

        public UnityEngine.Quaternion ToUnity()
        {
            return new UnityEngine.Quaternion((float)-y, (float)z, (float)x, (float)w);
        }
    }

    [Serializable]
    public class Pose
    {
        public Point position;
        public Quaternion orientation;

        public Pose()
        {
            position = new Point();
            orientation = new Quaternion();
        }

        public Pose(Vector3 pos, UnityEngine.Quaternion rot)
        {
            position = new Point(pos);
            orientation = new Quaternion(rot);
        }
    }

    [Serializable]
    public class PoseStamped
    {
        public Header header;
        public Pose pose;

        public PoseStamped(string frameId = "map")
        {
            header = new Header(frameId);
            pose = new Pose();
        }

        public PoseStamped(Vector3 pos, UnityEngine.Quaternion rot, string frameId = "map")
        {
            header = new Header(frameId);
            pose = new Pose(pos, rot);
        }
    }

    [Serializable]
    public class Twist
    {
        public Vector3D linear;
        public Vector3D angular;

        [Serializable]
        public class Vector3D
        {
            public double x;
            public double y;
            public double z;

            public Vector3D(double x = 0, double y = 0, double z = 0)
            {
                this.x = x;
                this.y = y;
                this.z = z;
            }
        }

        public Twist()
        {
            linear = new Vector3D();
            angular = new Vector3D();
        }
    }


    [Serializable]
    public class LaserScan
    {
        public Header header;
        public float angle_min;        //    ()
        public float angle_max;        //    ()
        public float angle_increment;  //    ()
        public float time_increment;   //    ()
        public float scan_time;        //    ()
        public float range_min;        //   ()
        public float range_max;        //   ()
        public float[] ranges;         //  
        public float[] intensities;    //   ()

        public LaserScan(string frameId = "laser")
        {
            header = new Header(frameId);
            ranges = new float[0];
            intensities = new float[0];
        }
    }

    [Serializable]
    public class Imu
    {
        public Header header;
        public Quaternion orientation;
        public double[] orientation_covariance;  // 3x3 matrix
        public Vector3D angular_velocity;
        public double[] angular_velocity_covariance;
        public Vector3D linear_acceleration;
        public double[] linear_acceleration_covariance;

        [Serializable]
        public class Vector3D
        {
            public double x, y, z;
        }

        public Imu(string frameId = "imu")
        {
            header = new Header(frameId);
            orientation = new Quaternion();
            orientation_covariance = new double[9];
            angular_velocity = new Vector3D();
            angular_velocity_covariance = new double[9];
            linear_acceleration = new Vector3D();
            linear_acceleration_covariance = new double[9];
        }
    }


    [Serializable]
    public class Odometry
    {
        public Header header;
        public string child_frame_id;
        public PoseWithCovariance pose;
        public TwistWithCovariance twist;

        [Serializable]
        public class PoseWithCovariance
        {
            public Pose pose;
            public double[] covariance;  // 6x6 matrix

            public PoseWithCovariance()
            {
                pose = new Pose();
                covariance = new double[36];
            }
        }

        [Serializable]
        public class TwistWithCovariance
        {
            public Twist twist;
            public double[] covariance;  // 6x6 matrix

            public TwistWithCovariance()
            {
                twist = new Twist();
                covariance = new double[36];
            }
        }

        public Odometry(string frameId = "odom", string childFrameId = "base_link")
        {
            header = new Header(frameId);
            child_frame_id = childFrameId;
            pose = new PoseWithCovariance();
            twist = new TwistWithCovariance();
        }
    }

    [Serializable]
    public class OccupancyGrid
    {
        public Header header;
        public MapMetaData info;
        public sbyte[] data;  // -1 = unknown, 0-100 = occupancy probability

        [Serializable]
        public class MapMetaData
        {
            public Header.Stamp map_load_time;
            public float resolution;  // meters/cell
            public uint width;        // cells
            public uint height;       // cells
            public Pose origin;       // pose of cell (0,0)

            public MapMetaData()
            {
                map_load_time = Header.Stamp.Now();
                origin = new Pose();
            }
        }

        public OccupancyGrid(string frameId = "map")
        {
            header = new Header(frameId);
            info = new MapMetaData();
            data = new sbyte[0];
        }
    }

    [Serializable]
    public class Path
    {
        public Header header;
        public PoseStamped[] poses;

        public Path(string frameId = "map")
        {
            header = new Header(frameId);
            poses = new PoseStamped[0];
        }
    }
}
