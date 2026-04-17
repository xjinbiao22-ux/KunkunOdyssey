using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
     传送门
     */

    // 要求物体必须有 Collider 和 AudioSource 组件
    [RequireComponent(typeof(Collider), typeof(AudioSource))]
    // 在 Unity 菜单中显示的路径
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Portal")]
    public class Portal : MonoBehaviour
    {
        #region 成员变量
        // 是否使用闪光效果
        public bool useFlash = true;

        #region 传送门
        // 出口传送门
        public Portal exit;
        // 出口的偏移量（防止玩家卡在门口）
        public float exitOffset = 1f;
        // 当前传送门的位置
        public Vector3 position => transform.position;
        // 当前传送门的朝向
        public Vector3 forward => transform.forward;
        #endregion

        #region 音效
        // 传送时播放的音效
        public AudioClip teleportClip;
        // 音频源
        protected AudioSource m_audio;
        #endregion

        // 碰撞体
        protected Collider m_collider;

        // 玩家相机
        protected PlayerCamera m_camera;
        #endregion

        #region 成员变量

        #region start
        // 初始化
        protected virtual void Start()
        {
            m_collider = GetComponent<Collider>();
            m_audio = GetComponent<AudioSource>();
            m_camera = FindObjectOfType<PlayerCamera>();
            // 设置碰撞体为触发器
            m_collider.isTrigger = true;
        }
        #endregion

        #region OnTriggerEnter
        // 当有物体进入触发器时调用
        protected virtual void OnTriggerEnter(Collider other)
        {
            #region 判断是否 该传送门对于的出口存在，并且进入的是玩家

            #region 是
            if (exit && other.TryGetComponent(out Player player))
            {
                #region 第一步：重置相机
                m_camera.CameraReset();
                #endregion

                #region 第二步：获取玩家输入的相机方向
                var inputDirection = player.inputs.GetMovementCameraDirection();
                #endregion

                #region player的height

                #region 第一步：计算玩家与当前传送门的高度差
                //var yOffset = player.transform.position.y - transform.position.y;
                var yOffset = player.unsizedPosition.y - transform.position.y;
                #endregion

                #region 第二步：设置玩家位置到出口处，并保持高度差
                player.transform.position = exit.position + Vector3.up * yOffset;
                #endregion

                #endregion

                #region player的forward

                player.FaceDirection(exit.forward);

                #region 如果玩家输入的相机方向与出口方向相反，则让玩家转身
                if (Vector3.Dot(inputDirection, exit.forward) < 0)
                {
                    player.FaceDirection(-exit.forward);
                }
                #endregion

                #endregion

                #region player的position
                player.transform.position += player.transform.forward * exit.exitOffset;
                #endregion

                #region player的velocity
                player.lateralVelocity = player.transform.forward * player.lateralVelocity.magnitude;
                #endregion

                #region 如果启用了闪光特效，则触发
                if (useFlash)
                {
                    Flash.instance?.Trigger();
                }
                #endregion

                // 播放传送音效
                m_audio.PlayOneShot(teleportClip);
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion
    }
}