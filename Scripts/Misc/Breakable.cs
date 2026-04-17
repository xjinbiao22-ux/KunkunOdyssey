using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    [RequireComponent(typeof(Collider), typeof(AudioSource))] // 要求挂载此脚本的物体必须带有Collider和AudioSource组件
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Breakable")] // 在Unity组件菜单中显示的路径
    public class Breakable : MonoBehaviour
    {
        #region 成员变量

        #region 是否可以被破坏
        /// <summary>
        /// 表示物体是否已经被破坏。
        /// </summary>
        public bool broken { get; protected set; }
        #endregion

        #region 事件
        /// <summary>
        /// 当物体被破坏时触发的事件。
        /// </summary>
        public UnityEvent OnBreak;
        #endregion

        #region 碰撞器
        //该物体的碰撞器组件引用
        protected Collider m_collider;
        #endregion

        #region 刚体
        // 该物体的刚体组件引用（如果存在）
        protected Rigidbody m_rigidBody;
        #endregion

        #region gameObject
        /// <summary>
        /// 用于显示的游戏对象（可破坏物体的模型等）。
        /// </summary>
        public GameObject display;
        #endregion

        #region 音效
        /// <summary>
        /// 破坏时播放的音效。
        /// </summary>
        public AudioClip clip;

        // 该物体的音频源组件引用
        protected AudioSource m_audio;
        #endregion

        #endregion

        #region 成员方法

        /// <summary>
        /// 触发破坏动作的方法。
        /// </summary>
        public virtual void Break()
        {
            #region 判断是否以被破坏

            #region 不是，则进行破坏处理
            if (!broken)
            {
                //以下全是成员变量

                #region 标记为已破坏
                broken = true;
                #endregion

                #region 禁用碰撞器，使其不再参与碰撞检测
                m_collider.enabled = false;
                #endregion

                #region 如果有刚体，将其设为运动学，停止物理模拟
                if (m_rigidBody)
                {
                    /*
                     Rigidbody：Unity 物理组件，负责重力、碰撞、速度、受力
                     isKinematic：是否为运动学刚体
                            true → 关闭物理模拟，只听代码 / 动画
                            false → 开启物理模拟，受引擎控制
                     */

                    m_rigidBody.isKinematic = true;
                }
                #endregion

                #region 隐藏显示的物体模型
                display.SetActive(false);
                #endregion

                #region 播放破坏音效
                m_audio.PlayOneShot(clip);
                #endregion

                #region 触发破坏事件，通知其他系统
                OnBreak?.Invoke();
                #endregion
            }
            #endregion

            #endregion
        }

        #endregion

        #region 生命周期函数

        /// <summary>
        /// 初始化组件引用。
        /// </summary>
        protected virtual void Start()
        {
            m_audio = GetComponent<AudioSource>();    // 获取AudioSource组件
            m_collider = GetComponent<Collider>();    // 获取Collider组件
            TryGetComponent(out m_rigidBody);         // 尝试获取Rigidbody组件（可能没有）
        }

        #endregion
    }
}