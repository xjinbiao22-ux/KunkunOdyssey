using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PLAYERTWO.PlatformerProject
{
	// 要求物体必须带有 Collider 组件（用于检测玩家进入范围）
	[RequireComponent(typeof(Collider))]
	public class Sign : MonoBehaviour
	{
        #region 成员变量

        #region 事件
  //      public UnityEvent onShow;            // 告示牌显示时触发的事件（可在 Inspector 里自定义）
		//public UnityEvent onHide;            // 告示牌隐藏时触发的事件
		#endregion

		[Space(15)]

        #region 文字设置
        [Header("Sign Settings")]
		[TextArea(15, 20)]  //在 Inspector 面板上，把这个字符串变量变成一个【大的、多行的文本输入框】，方便写长文字！
                            //第一个数字 15：最小显示 15 行高度
							//第二个数字 20：最大显示 20 行高度
        public string text = "Hello World";  // 告示牌上要显示的文字
		public float viewAngle = 90f;        // 玩家能看到告示牌的最大可视角度（视野范围）
        #endregion

        #region UI组件参数

        #region UI组件
        [Header("Canvas Settings")]
		public Canvas canvas;                // UI画布，用来展示告示文字
		public Text uiText;                  // UI文本组件，用来显示 text
        #endregion

        public float scaleDuration = 0.25f;  // 告示牌 UI 缩放动画的持续时间

        // 运行时使用的内部变量
        protected Vector3 m_initialScale;    // UI 初始缩放值（通常是正常显示大小）
		protected bool m_showing;            // 当前是否正在显示告示牌
		protected Collider m_collider;       // 当前物体的碰撞体（用来检测玩家是否在范围内）
		protected Camera m_camera;           // 主相机（用来计算视角）
        #endregion

        #endregion

        #region 成员方法

        #region show
        /// <summary>
        /// 显示告示牌（带缩放动画）
        /// </summary>
        public virtual void Show()
		{
			if (!m_showing)
			{
				m_showing = true;
				//onShow?.Invoke();  // 触发显示事件
				StopAllCoroutines();
				// 执行缩放动画：从 0 缩放到初始大小
				StartCoroutine(Scale(Vector3.zero, m_initialScale));
			}
		}
        #endregion

        #region hide
        /// <summary>
        /// 隐藏告示牌（带缩放动画）
        /// </summary>
        public virtual void Hide()
		{
			if (m_showing)
			{
				m_showing = false;
				//onHide?.Invoke();  // 触发隐藏事件
				StopAllCoroutines();
				// 执行缩放动画：从当前缩放到 0
				StartCoroutine(Scale(canvas.transform.localScale, Vector3.zero));
			}
		}
        #endregion

        #region 缩放协程
        /// <summary>
        /// 缩放动画协程
        /// </summary>
        protected virtual IEnumerator Scale(Vector3 from, Vector3 to)
		{
			var elapsedTime = 0f;
			var scale = canvas.transform.localScale;

			// 在 scaleDuration 时间内，逐帧插值缩放
			while (elapsedTime < scaleDuration)
			{
				scale = Vector3.Lerp(from, to, (elapsedTime / scaleDuration));
				canvas.transform.localScale = scale;
				elapsedTime += Time.deltaTime;
				yield return null;
			}

			// 确保最终缩放到目标值
			canvas.transform.localScale = to;
		}
        #endregion

        #endregion

        #region 生命周期函数

        #region awake
        /// <summary>
        /// 初始化
        /// </summary>
        protected virtual void Awake()
		{
            #region 文字
            uiText.text = text;                     // 设置 UI 显示的文字
            #endregion

            #region 引用组件
            m_collider = GetComponent<Collider>();  // 获取自身碰撞体
			m_camera = Camera.main;                 // 获取主相机
            #endregion

            #region 初始化
            m_initialScale = canvas.transform.localScale; // 记录初始缩放
			canvas.transform.localScale = Vector3.zero;   // 开始时先隐藏（缩放为 0）
			canvas.gameObject.SetActive(true);      // 确保画布处于激活状态
            #endregion
        }
        #endregion

        #region OnTriggerExit
        /// <summary>
        /// 玩家离开触发区域时隐藏告示牌
        /// </summary>
        protected virtual void OnTriggerExit(Collider other)
		{
            #region 判断靠近的是不是player
            if (other.CompareTag(GameTags.Player))
			{
				Hide();
			}
			#endregion
		}
        #endregion

        #region OnTriggerStay
        /// <summary>
        /// 玩家在触发范围内时，检测是否满足显示条件
        /// </summary>
        protected virtual void OnTriggerStay(Collider other)
		{
            #region 判断
            if (other.CompareTag(GameTags.Player))
			{
                // 玩家 → 告示牌的方向
                var direction = (other.transform.position - transform.position).normalized;

                #region 是否 player的正面与告示牌的角度 小于 可视角度
                // 玩家和告示牌正面的角度差
                var angleIsOk = Vector3.Angle(transform.forward, direction) < viewAngle;
                #endregion

                #region 是否 玩家高度是否大于告示牌底部（避免蹲下或在地板下触发）
                var allowedHeight = other.transform.position.y > m_collider.bounds.min.y;
                #endregion

                #region 相机是否在告示牌的前方（Dot < 0 表示面对着告示牌）
                var inCameraSight = Vector3.Dot(m_camera.transform.forward, transform.forward) < 0;
                #endregion

                #region 满足（角度、位置、相机朝向）以上条件时 → 显示
                if (angleIsOk && allowedHeight && inCameraSight)
				{
					Show();
				}
                else
                {
					Hide();
				}
                #endregion
			}
            #endregion
        }
        #endregion

        #endregion
    }
}
