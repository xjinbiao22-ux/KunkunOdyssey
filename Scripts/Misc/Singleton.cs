using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 通用单例基类，保证场景中该类型只有一个实例存在。
    /// 继承该类的任意 MonoBehaviour 子类都会自动变成单例。
    /// </summary>
    public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        /// <summary>
        /// 静态实例对象，用于全局访问。
        /// </summary>
        protected static T m_instance;

        /// <summary>
        /// 公有静态属性，外部通过 Singleton.instance 获取单例对象。
        /// 如果当前还没有实例，会自动在场景中查找一个。
        /// </summary>
        public static T instance
        {
            get
            {
                // 如果实例为空，则在场景中查找类型 T 的对象
                if (m_instance == null)
                {
                    m_instance = FindObjectOfType<T>();
                }

                return m_instance;
            }
        }

        #region awake（防止单例模式类被实例化多个）
        /// <summary>
        /// Awake 生命周期方法，用于确保单例唯一性。
        /// 如果当前对象不是单例实例，则销毁自己，避免重复存在。
        /// </summary>
        protected virtual void Awake()
        {
            /*
            万一有不懂的人，把这个单例模式，挂载在很多gameObject上
            此时awake就起到作用了
            第一个调用awake的单例实例，this 就等于它
            等后面调用awake的单例实例，this 不等于 它，就会摧毁单例实例挂载的gameobject
             */
            if (instance != this)
            {
                Destroy(gameObject);
            }
        }
        #endregion
    }
}