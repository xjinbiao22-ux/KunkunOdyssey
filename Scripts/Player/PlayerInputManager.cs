using UnityEngine;
using UnityEngine.InputSystem;

namespace PLAYERTWO.PlatformerProject
{
	/*
	 输入管理器原理：
	 第一步：在PlayerInputManager脚本里申明InputActionAsset变量，
	 
	 第二步：在projector窗口里创建InputActionAsset配置文件，并配置好这个文件 （配置各个InputAction）
	 
	 第三步：把InputActionAsset配置文件，托给PlayerInputManager脚本
	 
	 第四步：在PlayerInputManager脚本里，获得InputActionAsset配置文件里的InputAction
	  
	 第五步：当外部触发了该InputAction，
	  
	 */
	
	/// <summary>
	/// 玩家输入管理器  
	/// 负责缓存并提供各种输入的访问方法（移动、跳跃、冲刺等）。  
	/// 基于 Unity Input System 实现。
	/// </summary>
	[AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player Input Manager")]
	public class PlayerInputManager : MonoBehaviour
	{
		#region 成员变量
		
		#region 键盘
		
		#region 第一步：申明InputActionAsset变量
		//   来装  输入动作资源（在 Input System 中配置的 InputActionAsset）
		public InputActionAsset actions;
		#endregion
		
		#region 第二步：声明InputAction变量
		//  来装  缓存 “InputActionAsset actions” 变量中的   输入动作缓存InputAction
		protected InputAction m_movement;
		protected InputAction m_run;
		protected InputAction m_jump;
		protected InputAction m_dive;
		protected InputAction m_spin;
		protected InputAction m_pickAndDrop;
		protected InputAction m_crouch;
		protected InputAction m_airDive;
		protected InputAction m_stomp;
		protected InputAction m_releaseLedge;
		protected InputAction m_pause;
		protected InputAction m_look;
		protected InputAction m_glide;
		protected InputAction m_dash;
		protected InputAction m_grindBrake;
        #endregion

        #endregion

        #region 鼠标
        // 常量：鼠标设备名称
        protected const string k_mouseDeviceName = "Mouse";
        #endregion

        #region 主摄像机
        //主摄像机引用，用于计算相对移动方向
        protected Camera m_camera;
        #endregion

        #region 移动
        // 用于锁定移动方向的时间戳（当前时间小于此值时，禁止移动输入）
        protected float m_movementDirectionUnlockTime;
        #endregion

        #region 跳跃
        // 最近一次按下跳跃的时间，用于跳跃缓冲
        protected float? m_lastJumpTime = 0f;

        // 常量：跳跃缓冲时长（单位：秒）
		protected const float k_jumpBuffer = 0.15f;
        #endregion

        #endregion

        #region 成员方法

        #region 将InputActionAsset变量中的InputAction取出来
        /// <summary>
        /// 缓存 InputActionAsset 中的各类输入动作，避免每次查询时查找开销。
        /// </summary>
        protected virtual void CacheActions()
        {
        	m_movement = actions["Movement"];
        	m_run = actions["Run"];
        	m_jump = actions["Jump"];
        	m_dive = actions["Dive"];
        	m_spin = actions["Spin"];
        	m_pickAndDrop = actions["PickAndDrop"];
        	m_crouch = actions["Crouch"];
        	m_airDive = actions["AirDive"];
        	m_stomp = actions["Stomp"];
        	m_releaseLedge = actions["ReleaseLedge"];
        	m_pause = actions["Pause"];
        	m_look = actions["Look"];
        	m_glide = actions["Glide"];
        	m_dash = actions["Dash"];
        	m_grindBrake = actions["Grind Brake"];
        }
        #endregion

        #region 移动控制

        //玩家输入wasd键
        //      ↓
        //GetMovementCameraDirection方法中：先用GetMovementDirection（死锁判断）方法获得wasd键或手柄输入的二维向量，用GetMovementCameraDirection方法将其转化为相机的向量，并通过GetAxisWithCrossDeadZone方法转化为“三维向量”，用来进行移动
        //      ↓
        //GetLookDirection方法中：            用GetLookDirection方法获得鼠标或手柄输入的“二维向量”，                                                                    并通过GetAxisWithCrossDeadZone方法转化为“三位向量”，用来进行旋转

        #region 通过wasd（上下左右）键或手柄的输入，来获得方向向量，用来玩家的移动

        #region 获取移动键wasd 或 手柄输入的方向向量（带十字型死区判断）
        /// <summary>
        /// 获取移动方向输入（带十字型死区判断）
        /// 如果在锁定的0.25秒时间内，则返回 Vector3.zero
        /// </summary>
        public virtual Vector3 GetMovementDirection()
        {
            #region 第一步：判断是不是还在锁定时间内

            #region 是
            if (Time.time < m_movementDirectionUnlockTime)
            {
                #region 第二步：返回（0，0，0）
                return Vector3.zero;
                #endregion
            }
            #endregion

            #region 不是
            else
            {
                #region 第二步：通过保存的“输入动作缓存InputAction”变量，来获得外部输入
                var value = m_movement.ReadValue<Vector2>();
                #endregion

                #region 第三步：调用GetAxisWithCrossDeadZone并将结果转化为方向向量
                return GetAxisWithCrossDeadZone(value);
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 通过移动键WASD 或 手柄得到的方向向量，映射到相机的坐标系下的方向向量（不是世界坐标系的方向向量坐标，变为相机坐标系下的方向向量坐标，是世界坐标系的this.transform变为相机坐标系下的this.transform）
        /// <summary>
        /// 获取相机方向下的移动向量  
        /// 将输入方向映射到相机朝向（Y轴旋转）下
        /// </summary>
        public virtual Vector3 GetMovementCameraDirection()
        {
            #region 第一步：获得玩家通过 WASD 或 手柄 按键输入的本地移动方向
            var direction = GetMovementDirection();
            #endregion

            #region 第二步：判断是否有是有效输入（避免对零向量进行旋转计算，提升性能）

            #region 是
            //direction.sqrMagnitude：向量的平方长度
            if (direction.sqrMagnitude > 0)
        	{
                #region 将玩家输入的方向向量，变为，在相机的本地坐标系下，的方向向量

                #region 1、获得“此时Camera”绕“世界坐标的y轴”旋转了多少度 
                //Quaternion.AngleAxis(m_camera.transform.eulerAngles.y, Vector3.up)：创建一个围绕世界 Y 轴（向上）的旋转四元数
                //Quaternion.AngleAxis(旋转角度（单位：度）,旋转轴（世界坐标系）)绕某根轴旋转多少度”
                //                      参数1：m_camera.transform.eulerAngles.y：相机在 Y 轴的旋转角度（左右旋转）
                //                      参数2：Vector3.up：世界坐标系的向上方向（Y 轴）
                var rotation = Quaternion.AngleAxis(m_camera.transform.eulerAngles.y, Vector3.up);
                #endregion

                #region 2、将玩家输入的移动方向，映射到相机移动的方向
                direction = rotation * direction;
                #endregion

                #region 3、将旋转后的向量归一化（确保向量模长为 1）
                //旋转操作理论上不改变向量长度，但浮点运算可能产生微小误差，而玩家输入得到的方向向量模长都是1，确保长度为 1
                direction = direction.normalized;
                #endregion

                #endregion
            }
            #endregion

            #region 不是

            #endregion

            #endregion

            #region 第三步：传出
            return direction;
            #endregion
        }
        #endregion

        #endregion

        #region 通过鼠标或手柄的输入，              来获得方向向量，用来玩家的旋转

        #region 获取输入的观察方向Vector2 转化为Vecctor3
        /// <summary>
        /// 获取观察方向输入（鼠标时直接返回，手柄时使用死区修正）
        /// </summary>
        public virtual Vector3 GetLookDirection()
        {
            if( m_look.activeControl == null )
            {
                return new Vector3(0,0,0);
            }
            else
            {
                #region 第一步：通过保存的“输入动作缓存InputAction”变量，来检测鼠标输入
                var value = m_look.ReadValue<Vector2>();
                #endregion

                #region 第二步：判断是“鼠标控制视角”还是“手柄控制视角”（手柄控制视角就要进行死区修正）

                #region 鼠标控制
                if (IsLookingWithMouse())
        	    {
        		    return new Vector3(value.x, 0, value.y);
        	    }
                #endregion

                #region 手柄控制
                else
                {
                    return GetAxisWithCrossDeadZone(value);
                }
                #endregion

                #endregion
            }
        }
        #endregion

        #region 判断是否通过鼠标进行观察输入
        /// <summary>
        /// 判断是否通过鼠标进行观察输入
        /// </summary>
        public virtual bool IsLookingWithMouse()
        {
            #region 判断当前驱动Look动作的所激活控件是不是鼠标
            return m_look.activeControl.device.name.Equals(k_mouseDeviceName);
            #endregion
        }
        #endregion

        #endregion

        #region 根据传入的Vector2，通过映射，并通过十字形死区修正输入值，转化为Vector3

        #region 十字形死区修正输入值
        /// <summary>
        /// 根据十字形死区修正输入值（Input System 默认是圆形死区）
        /// </summary>
        /// <param name="axis">输入轴</param>
        public virtual Vector3 GetAxisWithCrossDeadZone(Vector2 axis)
        {
            #region 第一步：获取Unity 的新输入系统（Input System）中的默认的最小死区值
            //死区（DeadZone）：摇杆在中心位置时可能有微小的漂移，
            //                  死区就是过滤这些无效漂移的阈值（通常是 0~1 之间的小数，比如 0.1）。
            var deadzone = InputSystem.settings.defaultDeadzoneMin;
            #endregion

            #region 第二步：用“默认的最小死区值”过滤掉 “传入值的x轴，y轴”上的无效漂移的阈值

            #region x轴
            /*
             RemapToDeadzone(axis.x, deadzone)方法：
             因为加入了死区判断，所以取值范围 [0, 1] 或 [-1, 0] 变成了[deadzone, 1] 或 [-1, -deadzone]
             所以要重新映射，[deadzone, 1] 或 [-1, -deadzone] 重新映射到 [0, 1] 或 [-1, 0]
             */
            //x轴上的数的绝对值 > 死区阈值 ？ 重新映射后的值 ： 0
            axis.x = Mathf.Abs(axis.x) > deadzone ? RemapToDeadzone(axis.x, deadzone) : 0;
            //print("x：" + axis.x);
            #endregion

            #region y轴
            //y轴上的数的绝对值 > 死区阈值 ？ 重新映射后的值 ： 0
            axis.y = Mathf.Abs(axis.y) > deadzone ? RemapToDeadzone(axis.y, deadzone) : 0;
            //print("y：" +  axis.y);
            #endregion

            #endregion

            #region 第三步：返回（axis.x,0,axis.y）
            return new Vector3(axis.x, 0, axis.y);
            #endregion
        }
        #endregion

        #region 将输入值按给定死区[deadzone, 1] 或 [-1, -deadzone] 重新映射到 [0, 1] 或 [-1, 0]
        /// <summary>
        /// (value - deadzone) / (1-deadzone)
        /// 将输入值按给定死区[deadzone, 1] 或 [-1, -deadzone] 重新映射到 [0, 1] 或 [-1, 0]
        /// </summary>
        /// <param name="value">在[0, 1] 或 [-1, 0] 上值是多少</param>
        /// <param name="deadzone">死区阈值</param>
        /// <returns>在 [deadzone, 1] 或 [-1, -deadzone] 上值是多少</returns>
        protected float RemapToDeadzone(float value, float deadzone)
        {
            //protected float RemapToDeadzone(float value,float deadzone)=>(value - deadzone) / (1-deadzone);
            return (value - (value > 0 ? deadzone : -deadzone)) / (1 - deadzone);
        }
        #endregion

        #endregion

        #region 临时锁定移动方向输入
        /// <summary>
        /// 临时锁定移动方向输入
        /// </summary>
        /// <param name="duration">锁定时长（秒）</param>
        public virtual void LockMovementDirection(float duration = 0.25f)
        {
            m_movementDirectionUnlockTime = Time.time+duration;
        }
        #endregion

        #endregion

        #region 跳跃
        /// <summary>
        /// 判断是否触发跳跃（支持跳跃缓冲）
        /// </summary>
        public virtual bool GetJumpDown()
        {
            #region 第一步：判断是否：发生了跳跃、 连续按下跳跃键时后几次按下跳跃是否超过缓冲时间

            #region 可以跳跃
            if (m_lastJumpTime != null 
                && Time.time - m_lastJumpTime < k_jumpBuffer)
	        {
                #region 清空按下跳跃的时间记录
                m_lastJumpTime = null;
                #endregion

                #region 返回true，代表此次按下跳跃键可以跳跃
                return true;
                #endregion
            }
            #endregion

            #region 不可以跳跃
            else
            {
                return false;
            }
            #endregion

            #endregion
        }
        #endregion

        #region 提供给外部访问InputAction变量的方法，让外部知道那些键按下来了
        //以下是输入状态的快捷访问方法
        public virtual bool GetRun() => m_run.IsPressed();
        public virtual bool GetRunUp() => m_run.WasReleasedThisFrame();
        
        public virtual bool GetJumpUp() => m_jump.WasReleasedThisFrame();
        public virtual bool GetDive() => m_dive.IsPressed();
        public virtual bool GetSpinDown() => m_spin.WasPressedThisFrame();
        public virtual bool GetPickAndDropDown() => m_pickAndDrop.WasPressedThisFrame();
        public virtual bool GetCrouchAndCraw() => m_crouch.IsPressed();
        public virtual bool GetAirDiveDown() => m_airDive.WasPressedThisFrame();
        public virtual bool GetStompDown() => m_stomp.WasPressedThisFrame();
        public virtual bool GetReleaseLedgeDown() => m_releaseLedge.WasPressedThisFrame();
        public virtual bool GetGlide() => m_glide.IsPressed();
        public virtual bool GetDashDown() => m_dash.WasPressedThisFrame();
        public virtual bool GetGrindBrake() => m_grindBrake.IsPressed();
        public virtual bool GetPauseDown() => m_pause.WasPressedThisFrame();
        #endregion

        #endregion

        #region  生命周期函数

        protected virtual void Awake() => CacheActions();

		protected virtual void Start()
		{
			m_camera = Camera.main;
			actions?.Enable();
		}

		protected virtual void Update()
		{
			// 记录跳跃按下时间，用于实现跳跃缓冲
			if (m_jump.WasPressedThisFrame())
			{
				m_lastJumpTime = Time.time;
			}
		}

		protected virtual void OnEnable() => actions?.Enable();
		protected virtual void OnDisable() => actions?.Disable();
		
		#endregion
	}
}
