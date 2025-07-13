using System;

public static class ArrayUtils
{
    /// <summary>
    /// 返回一个新的数组，其元素为原数组向左循环移动 n 位。
    /// </summary>
    public static T[] RotateLeft<T>(T[] array, int n)
    {
        int len = array.Length;
        if (len == 0) return Array.Empty<T>();

        n = n % len;
        if (n == 0) return (T[])array.Clone();

        T[] result = new T[len];
        for (int i = 0; i < len; i++)
        {
            result[i] = array[(i + n) % len];
        }
        return result;
    }

    /// <summary>
    /// 原地将数组向左循环移动 n 位。
    /// </summary>
    public static void RotateLeftInPlace<T>(T[] array, int n)
    {
        int len = array.Length;
        if (len == 0) return;

        n = n % len;
        if (n == 0) return;

        T[] temp = new T[n];
        Array.Copy(array, 0, temp, 0, n);
        Array.Copy(array, n, array, 0, len - n);
        Array.Copy(temp, 0, array, len - n, n);
    }
}
