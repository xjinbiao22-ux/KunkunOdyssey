using UnityEngine;
using Cinemachine;

namespace PLAYERTWO.PlatformerProject
{
	// 要求该组件必须挂在 CinemachineVirtualCamera 上
	[RequireComponent(typeof(CinemachineVirtualCamera))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player Camera")]
	public class PlayerCamera : MonoBehaviour
	{
        #region 调节虚拟相机 的 成员变量

        #region public成员变量

        [Header("Camera Settings")]
		public Player player;              // 跟随的玩家对象
		public float maxDistance = 15f;    // 相机与目标的最大距离
		public float initialAngle = 20f;   // 初始俯仰角（相机上下角度）
		public float heightOffset = 1f;    // 相机相对玩家的垂直偏移量

		[Header("Following Settings")]

        #region VirtualCamera虚拟相机 死区设置
        public float verticalUpDeadZone = 0.15f;      // 在地面时，相机向上跟随的死区
		public float verticalDownDeadZone = 0.15f;    // 在地面时，相机向下跟随的死区
		public float verticalAirUpDeadZone = 4f;      // 在空中时，相机向上跟随的死区（设置多大都可以）
		public float verticalAirDownDeadZone = 0;     // 在空中时，相机向下跟随的死区（最好设置0，因为下落，很经常是不经意间掉下来，需要虚拟摄像机及时跟上，掉到那里去了）
        #endregion

        public float maxVerticalSpeed = 10f;          // 相机在地面时的最大垂直跟随速度
		public float maxAirVerticalSpeed = 100f;      // 相机在空中时的最大垂直跟随速度

		[Header("Orbit Settings")] // 相机环绕设置
		public bool canOrbit = true;                  // 是否允许手动环绕相机（否允许相机围绕player)
        public bool canOrbitWithVelocity = true;      // 是否允许通过速度带动相机旋转
		public float orbitVelocityMultiplier = 5;     // 速度驱动相机旋转的倍率

		[Range(0, 90)]
		public float verticalMaxRotation = 80;        // 相机俯仰角最大值

		[Range(-90, 0)]
		public float verticalMinRotation = -20;       // 相机俯仰角最小值

        #endregion

        #region protected成员变量

        #region Cinemachine大脑
        protected CinemachineBrain m_brain;           // Cinemachine 控制大脑
        #endregion

        #region Cinemachine VirtualCamera虚拟相机
        protected CinemachineVirtualCamera m_camera;  // 该脚本控制的虚拟相机
        #endregion

        #region VirtualCamera虚拟相机位置变量
        protected float m_cameraDistance;             // 当前相机与玩家的距离
		protected float m_cameraTargetYaw;            // 相机目标的水平角度
		protected float m_cameraTargetPitch;          // 相机目标的俯仰角

        protected Vector3 m_cameraTargetPosition;     // 相机下一帧的位置（用于插值过渡）
        #endregion

        #region VirtualCamera虚拟相机 的 body属性 选择的算法脚本
        protected Cinemachine3rdPersonFollow m_cameraBody; // 3D 跟随组件
        #endregion

        #region VirtualCamera虚拟相机 follow目标
        protected Transform m_target;                 // 相机跟随的目标点（在玩家上方一点）
        protected string k_targetName = "Player Follower Camera Target"; // 临时目标对象的名称
        #endregion

        #endregion

        #endregion

        #region 生命周期函数

        #region start 及其初始化函数
        /// <summary>
        /// Unity 生命周期：启动时初始化相机
        /// </summary>
        protected virtual void Start()
		{
			InitializeComponents();
			InitializeFollower();
			InitializeCamera();
		}

        #region 初始化组件
        /// <summary>
        /// 初始化组件
        /// </summary>
        protected virtual void InitializeComponents()
        {
            #region 找到Player脚本
            if (!player)
            {
                // 如果没有指定 player，则在场景中自动寻找
                //player = FindObjectOfType<Player>();
                player = GameObject.Find("Lily").GetComponent<Player>();
            }
            #endregion

            #region 初始化Cinemachine

            #region CinemachineVirtualCamera

            #region 找到虚拟相机脚本
            m_camera = GetComponent<CinemachineVirtualCamera>();
            #endregion

            #region 给虚拟相机挂载Cinemachine3rdPersonFollow算法脚本
            m_cameraBody = m_camera.AddCinemachineComponent<Cinemachine3rdPersonFollow>();
            #endregion

            #endregion

            #region CinemachineBrain

            #region 给相机挂载CinemachineBrain脚本
            m_brain = Camera.main.GetComponent<CinemachineBrain>();
            #endregion

            #endregion

            #endregion
        }
        #endregion

        #region 创建虚拟相机的跟随目标
        /// <summary>
        /// 创建相机的跟随目标（跟随点）
        /// </summary>
        protected virtual void InitializeFollower()
        {
            m_target = new GameObject(k_targetName).transform;
            m_target.position = player.transform.position;
        }
        #endregion

        #region 初始化虚拟相机设置
        /// <summary>
        /// 初始化相机设置
        /// </summary>
        protected virtual void InitializeCamera()
        {
            #region 相机跟随目标点
            m_camera.Follow = m_target.transform; // 相机跟随目标点
            #endregion

            #region 相机始终看向玩家
            m_camera.LookAt = player.transform;   // 相机始终看向玩家
            #endregion

            #region 重置相机到初始位置与角度
            CameraReset();
            #endregion
        }
        #endregion

        #region 重置相机到初始位置与角度
        /// <summary>
        /// 重置相机到初始位置与角度
        /// </summary>
        public virtual void CameraReset()
        {
            //摄像机与player的距离
            m_cameraDistance = maxDistance;
            //上下摇头
            m_cameraTargetPitch = initialAngle; // 设定初始俯仰角
                                                //左右摇头
            m_cameraTargetYaw = player.transform.rotation.eulerAngles.y; // 根据玩家朝向设定相机水平角
                                                                         //摄像机位置
            m_cameraTargetPosition = player.unsizedPosition + Vector3.up * heightOffset; // 初始位置
            MoveTarget();
            m_brain.ManualUpdate(); // 强制刷新相机
        }
        #endregion

        #endregion

        #region LateUpdate 及其函数
        /// <summary>
        /// Unity 生命周期：每帧在 LateUpdate 更新相机逻辑
        /// </summary>
        protected virtual void LateUpdate()
		{
            #region 相机角度调整
            HandleOrbit();        // 输入环绕
			HandleVelocityOrbit(); // 速度驱动环绕
            #endregion

            #region 水平跟随

            #endregion

            #region 垂直跟随
            HandleOffset();       // 高度跟随
            #endregion

            #region 更新下一帧相机的位置
            MoveTarget();         // 更新相机目标
            #endregion
        }

        #region 相机角度调整

        #region 手动相机环绕
        /// <summary>
        /// 手动环绕相机（通过输入控制旋转）
        /// </summary>
        protected virtual void HandleOrbit()
        {
            #region 第一步：判断是否允许相机围绕player

            #region 允许
            if (canOrbit)
            {
                /*
                 要保证不同帧率下，每秒“鼠标/手柄的输入”都使得摄像机旋转相同的角度
                 
                 鼠标：
                       鼠标的移动是离散的、基于像素的瞬时操作(计算机每次只判断鼠标移动了多少距离，所以不管帧率是 60 还是 30，鼠标在这一秒内只移动 100 像素)
                       所以鼠标不会受到帧率波动影响导致
                       每秒都会转动相同的角度

                 手柄：手柄摇杆是连续的、基于时间的模拟输入，
                       所以鼠标会受到帧率波动影响导致
                       而受到帧率的波动影响，我们就可以使用Time.deltaTime

                       注：而手柄每次的输入，基本都是单位向量

                         单位向量 *（每帧的间隔时间Time.deltaTime * 一秒多少帧）      
                        =单位向量 *（每帧的间隔时间Time.deltaTime * 1/每帧的间隔时间Time.deltaTime）
                        =单位模长 * 1    
                       这样子不会受到帧率波动影响导致

                  综上：我们得出一个公式：
                       单位向量("鼠标/手柄"每帧输入) *  时间倍率
                 */

                #region 第二步：从"玩家输入管理器PlayerInputManager"获取视角控制的向量 
                var direction = player.inputs.GetLookDirection();
                #endregion

                #region 第三步：判断是否 有实际的输入操作（向量的模长 >0）

                #region 是 
                if (direction.sqrMagnitude > 0)
                {
                    #region 第四步：判断是否 是鼠标的输入获得到的视角控制的向量 还是手柄
                    var usingMouse = player.inputs.IsLookingWithMouse();
                    #endregion

                    #region 第五步：赋值时间倍率
                    float deltaTimeMultiplier = usingMouse ? Time.timeScale : Time.deltaTime;
                    #endregion

                    #region 第六步：修改相机角度

                    #region “左右摇头”
                    m_cameraTargetYaw += direction.x * deltaTimeMultiplier;
                    #endregion

                    #region “上下摇头”
                    m_cameraTargetPitch -= direction.z * deltaTimeMultiplier;
                    m_cameraTargetPitch = ClampAngle(m_cameraTargetPitch, verticalMinRotation, verticalMaxRotation);
                    #endregion

                    #endregion
                }
                #endregion

                #region 不是，就跳过

                #endregion

                #endregion
            }
            #endregion

            #region 不允许

            #endregion

            #endregion
        }
        #endregion

        #region 如果玩家本身还有速度，就根据速度，来给“鼠标/键盘 输入”得到的m_cameraTargetYaw，再添加上一点位移
        /// <summary>
        /// 基于玩家移动速度自动旋转相机
        /// </summary>
        protected virtual void HandleVelocityOrbit()
        {
            if (canOrbitWithVelocity && player.isGrounded)
            {
                #region 第一步：将play世界空间中的方向向量“在世界坐标系下的坐标”转化为“在target的本地坐标系下的坐标”
                var localVelocity = m_target.InverseTransformVector(player.velocity);
                #endregion

                #region 第二步：
                m_cameraTargetYaw += localVelocity.x * orbitVelocityMultiplier * Time.deltaTime;
                #endregion
            }
        }
        #endregion

        #region “上下摇头”限制角度在给定区间内
        /// <summary>
        /// 限制角度在给定区间内
        /// </summary>
        protected virtual float ClampAngle(float angle, float min, float max)
        {
            if (angle < -360) angle += 360;
            if (angle > 360) angle -= 360;

            return Mathf.Clamp(angle, min, max);
        }
        #endregion

        #endregion

        #region 水平跟随（相机水平应该移动多少）
        //有body提供的Cinemachine3rdPersonFollow算法
        #endregion

        #region 垂直跟随（相机水平应该移动多少）

        #region 处理相机的高度偏移，让相机能平滑跟随的算法
        /// <summary>
        /// 处理相机的高度偏移，使其根据玩家位置平滑跟随
        /// </summary>
        protected virtual void HandleOffset()
        {
            //计算相机的y

            #region 目标位置
            //player碰撞体未发生缩放的中心位置 + 相机相对于follow的高度偏移
            var target = player.unsizedPosition + Vector3.up * heightOffset;
            #endregion

            #region 相机现在的位置
            var previousPosition = m_cameraTargetPosition;
            #endregion

            #region 相机现在的高度
            var targetHeight = previousPosition.y;
            #endregion

            #region 如果是在地面跟随
            if (player.isGrounded || VerticalFollowingStates())
            {
                #region 向上超出死区
                if (target.y > previousPosition.y + verticalUpDeadZone)
                {
                    // 玩家上升时，相机缓慢跟随
                    var offset = target.y - previousPosition.y - verticalUpDeadZone;
                    targetHeight += Mathf.Min(offset, maxVerticalSpeed * Time.deltaTime);
                }
                #endregion

                #region 向下超出死区
                else if (target.y < previousPosition.y - verticalDownDeadZone)
                {
                    // 玩家下降时，相机缓慢跟随
                    var offset = target.y - previousPosition.y + verticalDownDeadZone;
                    targetHeight += Mathf.Max(offset, -maxVerticalSpeed * Time.deltaTime);
                }
                #endregion
            }

            #endregion

            #region 如果是在空中跟随（比如：空中滑行，空中俯冲，上跳，后跳）

            #region 向上超出死区
            else if (target.y > previousPosition.y + verticalAirUpDeadZone)
            {
                //第一步：向上超出死区多少高度
                var offset = target.y - previousPosition.y - verticalAirUpDeadZone;
                //第二步：摄像机向上跟，可以从“向上速度 * Time.deltaTime”和“向上超出死区多少高度”中选出最小的
                targetHeight += Mathf.Min(offset, maxAirVerticalSpeed * Time.deltaTime);
            }
            #endregion

            #region 向下超出死区
            else if (target.y < previousPosition.y - verticalAirDownDeadZone)
            {
                //第一步：向下超出死区多少高度
                var offset = target.y - previousPosition.y + verticalAirDownDeadZone;
                //第二步：摄像机向下跟，可以从“向下速度 * Time.deltaTime”和“向下超出死区多少高度”中选出最大的
                targetHeight += Mathf.Max(offset, -maxAirVerticalSpeed * Time.deltaTime);
            }
            #endregion

            #endregion

            #region 更新下一帧虚拟相机位置
            m_cameraTargetPosition = new Vector3(target.x, targetHeight, target.z);
            #endregion
        }
        #endregion

        #region 判断是否处于需要竖直跟随的状态
        /// <summary>
        /// 判断是否处于需要竖直跟随的状态（如游泳、爬杆、靠墙下滑、抓住悬崖、爬上悬崖、轨道滑行）
        /// </summary>
        protected virtual bool VerticalFollowingStates()
        {
            return player.states.IsCurrentOfType(typeof(SwimPlayerState)) ||
                   player.states.IsCurrentOfType(typeof(PoleClimbingPlayerState)) ||
                   player.states.IsCurrentOfType(typeof(WallDragPlayerState)) ||
                   player.states.IsCurrentOfType(typeof(LedgeHangingPlayerState)) ||
                   player.states.IsCurrentOfType(typeof(LedgeClimbingPlayerState)) ||
                   player.states.IsCurrentOfType(typeof(RailGrindPlayerState));
        }
        #endregion

        #endregion

        #region 更新下一帧相机的位置
        /// <summary>
        /// 移动相机跟随的目标点，使相机逐帧更新位置和角度
        /// </summary>
        protected virtual void MoveTarget()
        {
            m_target.position = m_cameraTargetPosition;
            m_target.rotation = Quaternion.Euler(m_cameraTargetPitch, m_cameraTargetYaw, 0.0f);
            m_cameraBody.CameraDistance = m_cameraDistance;
        }
        #endregion

        #endregion

        #endregion
    }
}
