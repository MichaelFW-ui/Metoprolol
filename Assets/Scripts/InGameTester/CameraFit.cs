using UnityEngine;

public static class CameraFit
{
    /// <summary>
    /// 让相机把 bounds 完整装进画面，留 margin 边界。
    /// 支持正交/透视。相机朝向不改变，只在自己的 forward 反方向上平移/调整 size。
    /// </summary>
    public static void Fit(Camera cam, Bounds bounds, float margin = 1.1f)
    {
        if (!cam) return;
        margin = Mathf.Max(1.0f, margin);

        // 目标中心
        Vector3 center = bounds.center;

        // 先把相机对准中心
        cam.transform.LookAt(center, Vector3.up);

        if (cam.orthographic)
        {
            // 计算需要的 orthographicSize
            float halfFovRad = cam.fieldOfView * Mathf.Deg2Rad * 0.5f; // 透视备用
            // 在正交下，size 只与 bounds 在摄像机局部平面上的投影尺寸有关
            Vector3 ext = bounds.extents;
            float aspect = cam.aspect;

            // 把 bounds 的 8 个角投影到相机的局部平面，求最大 x/y
            Vector3[] corners = new Vector3[8];
            int i = 0;
            for (int xi = -1; xi <= 1; xi += 2)
                for (int yi = -1; yi <= 1; yi += 2)
                    for (int zi = -1; zi <= 1; zi += 2)
                        corners[i++] = center + Vector3.Scale(ext, new Vector3(xi, yi, zi));

            // 转到相机空间
            Matrix4x4 w2c = cam.worldToCameraMatrix;
            float maxX = 0f, maxY = 0f;
            for (int k = 0; k < 8; k++)
            {
                Vector3 v = w2c.MultiplyPoint(corners[k]);
                maxX = Mathf.Max(maxX, Mathf.Abs(v.x));
                maxY = Mathf.Max(maxY, Mathf.Abs(v.y));
            }

            float sizeX = maxX / aspect;
            float needed = Mathf.Max(sizeX, maxY) * margin;

            cam.orthographicSize = Mathf.Max(0.001f, needed);

            // 把相机沿自身前向的反方向挪到能看到物体（正交下距离不影响尺寸，只保证不在物体里面）
            float minDist = bounds.extents.magnitude + 1f;
            cam.transform.position = center - cam.transform.forward * minDist;
        }
        else
        {
            // 透视：根据 FOV/纵横比计算需要的距离
            float fovY = cam.fieldOfView * Mathf.Deg2Rad;
            float fovX = 2f * Mathf.Atan(Mathf.Tan(fovY * 0.5f) * cam.aspect);

            // 在相机坐标系下求包围盒
            Matrix4x4 w2c = cam.worldToCameraMatrix;
            Vector3[] corners = new Vector3[8];
            Vector3 ext = bounds.extents;
            int i = 0;
            for (int xi = -1; xi <= 1; xi += 2)
                for (int yi = -1; yi <= 1; yi += 2)
                    for (int zi = -1; zi <= 1; zi += 2)
                        corners[i++] = bounds.center + Vector3.Scale(ext, new Vector3(xi, yi, zi));

            float maxX = 0f, maxY = 0f, maxZ = 0f;
            for (int k = 0; k < 8; k++)
            {
                Vector3 v = w2c.MultiplyPoint(corners[k]);
                maxX = Mathf.Max(maxX, Mathf.Abs(v.x));
                maxY = Mathf.Max(maxY, Mathf.Abs(v.y));
                maxZ = Mathf.Min(maxZ == 0 ? v.z : Mathf.Min(maxZ, v.z), v.z); // 最靠近相机的 z（负）
            }

            // 为了让物体完全装下，需要的距离由横向/纵向限制决定
            float distX = maxX / Mathf.Tan(fovX * 0.5f);
            float distY = maxY / Mathf.Tan(fovY * 0.5f);
            float neededDist = Mathf.Max(distX, distY) * margin;

            // 相机位于目标中心的反向
            cam.transform.position = center - cam.transform.forward * neededDist;

            // 确保 near < 距离 < far
            float d = Vector3.Distance(cam.transform.position, center);
            if (cam.nearClipPlane > d - bounds.extents.magnitude)
                cam.nearClipPlane = Mathf.Max(0.01f, d - bounds.extents.magnitude - 0.1f);
            if (cam.farClipPlane < d + bounds.extents.magnitude)
                cam.farClipPlane = d + bounds.extents.magnitude + 1f;
        }
    }
}
