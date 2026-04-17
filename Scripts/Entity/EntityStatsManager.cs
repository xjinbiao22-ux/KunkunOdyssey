using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*                                      MonoBehaviour
     *                                          ↓
     *                                  EntityStatsManager<T>
     *              ↓                                                               ↓ 
     *       EnemyStatsManager                                                  PlayerStatsManager
     *  其成员变量 EntityStats<T> current；就可以在外部拖入scriptableObject
     */

    /*
     每一个entity都要加上该脚本，如果该entity有好几种状态，就要在inspector上加入不同的状态数值类
     */

    //实体数据管理类
    // 泛型抽象类，用于管理指定类型的属性集，T 必须继承自 EntityStats<T>
    public abstract class EntityStatsManager<T> : MonoBehaviour where T : EntityStats<T>
    {
        #region 成员变量/属性
        
        #region 存放所有可用的属性集（例如：player、还有enemy1、enemy2）
        public T[] stats;
        #endregion
        
        #region 当前激活的是那个类的属性实例
        /// <summary>
        /// 当前激活的属性实例
        /// </summary>
        public T current { get; protected set; }
        #endregion

        #endregion

        #region 成员方法

        #region Change
        /// <summary>
        /// 切换当前属性到指定索引的属性集
        /// </summary>
        /// <param name="to">想要切换到的属性索引</param>
        public virtual void Change(int to)
        {
            #region 确保索引合法
            if (to >= 0 && to < stats.Length)
            {
                // 如果当前属性集不是传进来要求的，则进行切换
                if (current != stats[to])
                {
                    current = stats[to];
                }
            }
            #endregion
        }
        #endregion

        #region start
        // 启动时自动初始化 current 为 stats 数组中的第一个属性集（如果有）
        protected virtual void Start()
        {
            if (stats.Length > 0)
            {
                current = stats[0];
            }
        }
        #endregion

        #endregion
    }
}