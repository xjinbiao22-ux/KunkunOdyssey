using UnityEngine;
using System.Collections;
using Unity.VisualScripting;

namespace PLAYERTWO.PlatformerProject
{
	// 在 Unity 菜单中的路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Glider")]
	public class Glider : MonoBehaviour
	{
        #region 成员变量

        #region 玩家引用
        // 关联的玩家对象
        public Player player;
        #endregion

        #region 音效
        [Header("Audio Settings")]
		// 打开滑翔翼时播放的音效
		public AudioClip openAudio;
		// 收起滑翔翼时播放的音效
		public AudioClip closeAudio;

		// 用于播放音效的 AudioSource
		protected AudioSource m_audio;
        #endregion

        // 滑翔时的拖尾特效（可以有多个）
        public TrailRenderer[] trails;
		// 滑翔翼展开或收起的缩放动画时长
		public float scaleDuration = 0.7f;

        #endregion

        #region 成员方法

        #region 设置拖尾特效是否开启
        /// <summary>
        /// 设置拖尾特效是否开启
        /// </summary>
        protected virtual void SetTrailsEmitting(bool value)
		{
			if (trails == null) return;

			foreach (var trail in trails)
			{
				trail.emitting = value;
			}
		}
        #endregion

        #region 缩放滑翔翼
        /// <summary>
        /// 协程：在指定时间内平滑缩放滑翔翼
        /// </summary>
        /// <param name="from">起始缩放</param>
        /// <param name="to">目标缩放</param>
        protected IEnumerator ScaleGliderRoutine(Vector3 from, Vector3 to)
		{
            #region 时间
            var time = 0f;
            #endregion

            #region 初始缩放
            transform.localScale = from;
            #endregion

            #region 目标缩放

            #endregion

            #region 在 scaleDuration 时间内逐渐插值到目标缩放
            while (time < scaleDuration)
			{
				var scale = Vector3.Lerp(from, to, time / scaleDuration);
				transform.localScale = scale;
				time += Time.deltaTime;
				yield return null;
			}
            #endregion

            // 最后确保完全缩放到目标值
            transform.localScale = to;
		}
        #endregion

        #endregion

        #region start
        /// <summary>
        /// Unity 生命周期：开始时初始化
        /// </summary>
        protected virtual void Start()
		{
			InitializePlayer();   // 初始化玩家引用
			InitializeAudio();    // 初始化音效
			InitializeCallbacks();// 绑定事件
			InitializeGlider();   // 初始化滑翔翼（隐藏）
		}

        #region 初始化玩家引用
        /// <summary>
        /// 初始化玩家（如果没手动绑定，则自动寻找父对象上的 Player）
        /// </summary>
        protected virtual void InitializePlayer()
        {
            if (!player)
                player = GetComponentInParent<Player>();
        }
        #endregion

        #region 初始化音效
        /// <summary>
        /// 初始化音效（如果没有 AudioSource，就自动添加一个）
        /// </summary>
        protected virtual void InitializeAudio()
        {
            if (!TryGetComponent(out m_audio))
                m_audio = gameObject.AddComponent<AudioSource>();
        }
        #endregion

        #region 绑定玩家的事件回调：
        /// <summary>
        /// 绑定玩家的事件回调：
        /// - 开始滑翔 → 展示滑翔翼
        /// - 停止滑翔 → 收起滑翔翼
        /// </summary>
        protected virtual void InitializeCallbacks()
        {
            //滑翔伞在player体系下，可以直接引用监听

            #region 展示滑翔翼
            player.playerEvents.OnGlidingStart.AddListener(ShowGlider);
            #endregion

            #region 隐藏滑翔翼
            player.playerEvents.OnGlidingStop.AddListener(HideGlider);
            #endregion
        }

        #region 展示滑翔翼
        /// <summary>
        /// 展示滑翔翼（带缩放动画 + 打开拖尾 + 播放音效）
        /// </summary>
        protected virtual void ShowGlider()
        {
            #region 第一步：停止该脚本下的所有协程
            StopAllCoroutines(); // 停止正在运行的缩放动画，避免冲突
            #endregion

            #region 第二步：开启 降落伞缩放协程
            StartCoroutine(ScaleGliderRoutine(Vector3.zero, Vector3.one)); // 缩放到正常大小
            #endregion

            #region 第三步：开启 拖尾特效
            SetTrailsEmitting(true);
            #endregion

            #region 第四步：播放 展开音效
            m_audio.PlayOneShot(openAudio); // 
            #endregion
        }
        #endregion

        #region 隐藏滑翔翼
        /// <summary>
        /// 隐藏滑翔翼（带缩放动画 + 关闭拖尾 + 播放音效）
        /// </summary>
        protected virtual void HideGlider()
        {
            #region 第一步：停止该脚本下的所有协程
            StopAllCoroutines(); // 停止正在运行的缩放动画，避免冲突
            #endregion

            #region 第二步：开启 降落伞缩放协程
            StartCoroutine(ScaleGliderRoutine(Vector3.one, Vector3.zero)); // 缩放到0
            #endregion

            #region 第三步：关闭 拖尾特效
            SetTrailsEmitting(false); 
            #endregion

            #region 第四步：播放 收起音效
            m_audio.PlayOneShot(closeAudio);
            #endregion
        }
        #endregion

        #endregion

        #region 初始化滑翔翼
        /// <summary>
        /// 初始化滑翔翼：隐藏（缩放为0，拖尾关闭）
        /// </summary>
        protected virtual void InitializeGlider()
        {
            SetTrailsEmitting(false);
            transform.localScale = Vector3.zero;
        }
        #endregion

        #endregion
    }
}
