using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	//Pole（杆子） 脚本主要用于 平台游戏中的爬杆功能
	// 确保物体上必须有一个 CapsuleCollider 组件
	[RequireComponent(typeof(CapsuleCollider))]
	// 在 Unity 编辑器菜单中添加组件的路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Pole")]
	public class Pole : MonoBehaviour
	{
        #region 成员变量
        /// <summary>
        /// 返回该 Pole 的 Collider（强制为 CapsuleCollider 类型）
        /// 使用 new 关键字隐藏基类的 collider 属性
        /// </summary>
        public new CapsuleCollider collider { get; protected set; }

		/// <summary>
		/// 返回 Pole 的半径
		/// 其实就是 CapsuleCollider 的半径
		/// </summary>
		public float radius => collider.radius;

		/// <summary>
		/// 返回 Pole 的中心点
		/// 这里使用 Transform 的世界坐标
		/// </summary>
		public Vector3 center => transform.position;
        #endregion

        #region 成员方法

        #region 获取某个 Transform 面向 Pole 的方向，并返回两者的距离

        #region 获取某个 Transform 面向 Pole 的方向，不获取两者的距离
        /// <summary>
        /// 获取某个 Transform 面向 Pole 的方向
        /// </summary>
        /// <param name="other">目标 Transform（一般就是指player）</param>
        /// <returns>从目标指向 Pole 的方向向量</returns>
        public Vector3 GetDirectionToPole(Transform other) => GetDirectionToPole(other, out _);
        #endregion

        #region 获取某个 Transform 面向 Pole 的方向，并返回两者的距离
        /// <summary>
        /// 获取某个 Transform 面向 Pole 的方向，并返回两者的距离
        /// </summary>
        /// <param name="other">目标 Transform（一般就是指player）</param>
        /// <param name="distance">输出：与 Pole 的水平距离</param>
        /// <returns>从目标指向 Pole 的单位向量</returns>
        public Vector3 GetDirectionToPole(Transform other, out float distance)
		{
            #region 第一步：求 目标Transform 和 pole的水平距离（不考虑y轴方向）
            var target = new Vector3(center.x, other.position.y, center.z) - other.position;
            #endregion

            #region 第二步：计算距离（向量长度）
            distance = target.magnitude;
            #endregion

            #region 第三步：返回标准化方向向量
            return target / distance;
            #endregion
        }
        #endregion

        #endregion

        #region 将一个点的高度限制在 Pole 的长度范围内
        /// <summary>
        /// 将一个点的高度限制在 Pole 的范围内
        /// </summary>
        /// <param name="point">需要被约束的点</param>
        /// <param name="offset">上下偏移量，用于调整 Pole 的最小/最大高度范围</param>
        /// <returns>被约束到 Pole 高度范围内的新点</returns>
        public Vector3 ClampPointToPoleHeight(Vector3 point, float offset)
		{
            #region 第一步：计算 Pole 的最低点（加上偏移）
            //pole的collider的最低点
            var minHeight = collider.bounds.min.y + offset;//player的脚不能接地
            #endregion

            #region 第二步：计算 Pole 的最高点（减去偏移）
            //pole的collider的最高点
            var maxHeight = collider.bounds.max.y - offset;//player的头不能超过pole
            #endregion

            #region 第三步：将点的 y 值限制在 minHeight 和 maxHeight 之间
            var clampedHeight = Mathf.Clamp(point.y, minHeight, maxHeight);
            #endregion

            #region 第四步：返回新的点（x、z 不变，只修改 y）
            return new Vector3(point.x, clampedHeight, point.z);
            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        /// <summary>
        /// 初始化时设置 Pole 的 Tag 和 Collider 引用
        /// </summary>
        protected virtual void Awake()
		{
			// 设置物体的 Tag 为 "Pole"
			tag = GameTags.Pole;

			// 获取物体上的 CapsuleCollider 组件
			collider = GetComponent<CapsuleCollider>();
		}

        #endregion
    }
}
