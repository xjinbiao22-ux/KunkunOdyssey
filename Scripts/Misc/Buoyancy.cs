using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
    
    给想物体实现在水中有浮力，就可以在该物体身上加上该脚本

     */

    [RequireComponent(typeof(Rigidbody))]  // 要求该物体必须挂载Rigidbody组件
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Buoyancy")] // 组件菜单路径
    public class Buoyancy : MonoBehaviour
    {
        #region 成员变量
        /// <summary>
        /// 浮力的大小。
        /// </summary>
        public float force = 10f;

        // 物体自身的刚体组件引用
        protected Rigidbody m_rigidbody;
        #endregion

        #region 生命周期函数

        #region awake
        /// <summary>
        /// 初始化，获取刚体组件。
        /// </summary>
        protected virtual void Awake()
        {
            m_rigidbody = GetComponent<Rigidbody>();
        }
        #endregion

        #region OnTriggerStay
        /// <summary>
        /// 当物体持续处于触发器区域时调用。
        /// </summary>
        /// <param name="other">触发器碰撞体。</param>
        protected virtual void OnTriggerStay(Collider other)
        {
            #region 第一步：先判断触发器是否为水体（标签为 VolumeWater）

            #region 是
            if (other.CompareTag(GameTags.VolumeWater))
            {
                #region 第二步：判断物体是否部分或完全在水体内部（Y轴位置低于水面）
                //当物体的y轴坐标 低于 水面高度的坐标 就给浮力
                if (transform.position.y < other.bounds.max.y)
                {
                    #region 第三步：计算浮力乘数，基于物体沉没的深度，范围为0~1
                    var multiplier = Mathf.Clamp01(other.bounds.max.y - transform.position.y);
                    #endregion

                    #region 第四步：计算向上的浮力向量
                    var buoyancy = Vector3.up * force * multiplier;
                    #endregion

                    #region 第五步：作用浮力到刚体上
                    m_rigidbody.AddForce(buoyancy);
                    #endregion
                }
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion
    }
}