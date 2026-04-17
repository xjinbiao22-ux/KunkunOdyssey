using System.Collections.Generic;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	/*
	 脚步声
	 */

	[RequireComponent(typeof(Player))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player Footsteps")]
	public class PlayerFootsteps : MonoBehaviour
	{
		#region 数据结构
		[System.Serializable]
        public class Surface
        {
        	/// <summary>
        	/// 表示地面类型的标签
        	/// </summary>
        	public string tag;

        	/// <summary>
        	/// 玩家在该地面上的脚步声音数组
        	/// </summary>
        	public AudioClip[] footsteps;

        	/// <summary>
        	/// 玩家在该地面上的落地声音数组
        	/// </summary>
        	public AudioClip[] landings;
        }
        #endregion

        #region 成员变量

        #region 特殊地板

        #region 提供给外部在inspector窗口配置用的
        /// <summary>
        /// 各种地面类型及其对应的音效配置
        /// </summary>
        public Surface[] surfaces;
        #endregion

        #region inspector窗口配置的转存到这里

        #region 不同地板的脚步声
        /// <summary>
        /// 存储不同地面类型的脚步声映射
        /// </summary>
        protected Dictionary<string, AudioClip[]> m_footsteps = new Dictionary<string, AudioClip[]>();
        #endregion

        #region 不同地板的落地声
        /// <summary>
        /// 存储不同地面类型的落地声映射
        /// </summary>
        protected Dictionary<string, AudioClip[]> m_landings = new Dictionary<string, AudioClip[]>();
        #endregion

        #endregion

        #endregion

        #region 默认地板

        #region 默认地板的脚步声
        /// <summary>
        /// 默认脚步声（当未匹配到地面类型时使用）
        /// </summary>
        public AudioClip[] defaultFootsteps;
        #endregion

        #region 默认地板的落地声
        /// <summary>
        /// 默认落地声（当未匹配到地面类型时使用）
        /// </summary>
        public AudioClip[] defaultLandings;
        #endregion

        #endregion


        [Header("General Settings")]
		/// <summary>
		/// 玩家每走多少距离触发一次脚步声
		/// </summary>
		public float stepOffset = 1.25f;

		/// <summary>
		/// 脚步声音量
		/// </summary>
		public float footstepVolume = 0.5f;

		/// <summary>
		/// 上一次的水平位置（用于计算移动距离）
		/// </summary>
		protected Vector3 m_lastLateralPosition;

		/// <summary>
		/// 玩家引用
		/// </summary>
		protected Player m_player;

		/// <summary>
		/// 播放音效的组件
		/// </summary>
		protected AudioSource m_audio;
        #endregion

        #region 成员方法

        #region 播放脚步音效（从给定的音效数组中随机播放一个音效）
        /// <summary>
        /// 从给定的音效数组中随机播放一个音效
        /// </summary>
        protected virtual void PlayRandomClip(AudioClip[] clips)
		{
			if (clips.Length > 0)
			{
				var index = Random.Range(0, clips.Length);
				m_audio.PlayOneShot(clips[index], footstepVolume);
			}
		}
        #endregion

        #region 播放落地音效（根据地面类型选择对应的音效）
        /// <summary>
        /// 播放落地音效（根据地面类型选择对应的音效）
        /// </summary>
        protected virtual void Landing()
		{
			if (!m_player.onWater)
			{
				if (m_landings.ContainsKey(m_player.groundHit.collider.tag))
				{
					PlayRandomClip(m_landings[m_player.groundHit.collider.tag]);
				}
				else
				{
					PlayRandomClip(defaultLandings);
				}
			}
		}
        #endregion

        #endregion

        #region 生命周期函数

        #region Start
        /// <summary>
        /// 初始化：绑定玩家事件，设置音效组件，加载地面音效数据
        /// </summary>
        protected virtual void Start()
		{
            #region 第一步：引用player实例
            m_player = GetComponent<Player>();
            #endregion

            #region 第二步：监听是否落地
            //m_player和PlayerFootsteps一个体系所以可以直接引用监听
            m_player.entityEvents.OnGroundEnter.AddListener(Landing);
            #endregion

            #region 第三步：引用AudioSource实例
            if (!TryGetComponent(out m_audio))
			{
				m_audio = gameObject.AddComponent<AudioSource>();
			}
            #endregion

            #region 第四步：初始化 各种地面类型  及其  对应的音效配置
            foreach (var surface in surfaces)
			{
				m_footsteps.Add(surface.tag, surface.footsteps);
				m_landings.Add(surface.tag, surface.landings);
			}
            #endregion
        }
        #endregion

        #region Update
        /// <summary>
        /// 每帧检测玩家是否在行走，并在移动达到步长时播放脚步声
        /// </summary>
        protected virtual void Update()
		{
            #region 判断玩家是否 “在地板上” 并且 “玩家当前状态是WalkPlayerState”

            #region 是
            if (m_player.isGrounded && m_player.states.IsCurrentOfType(typeof(WalkPlayerState)))
			{
                #region 走路得走出一步的距离，才能有脚步声（不然移动0.001也要发出脚步声，就会音效就会炸）

                #region 当前位置（忽略y方向）
                var position = transform.position;
				var lateralPosition = new Vector3(position.x, 0, position.z);
                #endregion

                #region “当前的位置”和“上一次发声的位置”的距离
                var distance = (m_lastLateralPosition - lateralPosition).magnitude;
                #endregion

                #endregion

                #region 是否达到一步步长了，是的话就播放音效，并且更换上一次发声的位置

                #region 是
                if (distance >= stepOffset)
				{
                    #region 播放音效：引用player检测到的地板tag，判断是否是特殊地板

                    #region 是
                    if (m_footsteps.ContainsKey(m_player.groundHit.collider.tag))
					{
						PlayRandomClip(m_footsteps[m_player.groundHit.collider.tag]);
					}
                    #endregion

                    #region 不是
                    else
                    {
						PlayRandomClip(defaultFootsteps);
					}
                    #endregion

                    #endregion

                    #region 更换上一次发声的位置
                    m_lastLateralPosition = lateralPosition;
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion
    }
}
