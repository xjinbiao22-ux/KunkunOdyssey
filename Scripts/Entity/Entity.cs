using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem.XR;
using UnityEngine.Splines;
using UnityEngine.XR;

namespace PLAYERTWO.PlatformerProject
{
    /*					MonoBehaviour
     *					    ↓
     *					EntityBase
	 *						↓
	 *				Entity<T>；where T : Entity<T>
	 *				↓					↓		
	 *	Enemy: Entity<Enemy>		    player: Entity<player>
	 */

    /*
     Unity 默认的 CharacterController 初始值
     
     Slope Limit
     Step Offset
     Skin Width = 0.08f
     Min Move Distance
     Center = (0, 1, 0)
     Radius = 0.5f
     Height = 2.0f

     我们这个游戏都会调整模型，让其尽量贴CharacterControlle
     
     controller.skinWidth：        渗透检测的时候，生成的盒状体长是 CharacterControlle.radius * 2f - controller.skinWidth（因为radius * 2f位置被CharacterControlle占了，
                                                                                                            radius * 2f + controller.skinWidth 被 skinWidth 缓冲占了）
                                   接触(碰撞)检测的时候，胶囊体的半径是 controller.skinWidth + skinOffset + Physics.defaultContactOffset + CharacterControlle.radius    
     Physics.defaultContactOffset：每一帧动态生成的胶囊碰撞体
     */

    /// <summary>
    /// 将所有实体，将其共同属性，行为，抽象出一个抽象类出来
    /// </summary>
    public abstract class EntityBase : MonoBehaviour
	{
        #region  成员变量/属性

        //protected readonly float m_penetrationOffset = -0.1f;        // 渗透检测偏移

        #region 让Entity参于 物理系统的变量：

        /*
         让Entity参于 物理系统的变量：

         1、控制player位移：角色控制器（不参与碰撞检测，但是 渗透检测生成的盒状碰撞器、碰撞检测生成的胶囊碰撞器、轨道状态下生成的胶囊碰撞器；都需要依靠碰撞器的参数 ）

         2、碰撞检测下：碰撞器：每帧动态创建一个胶囊碰撞体，检测接触到的碰撞
                        装碰撞到的碰撞器
                
         3、轨道状态下：碰撞器和钢体
                        不装碰撞到的碰撞器                        

         4、渗透检测下：碰撞器
                        装碰撞到的碰撞器
         */

        #region 角色控制器

        #region 引用角色控制器组件
        public CharacterController controller { get; protected set; } // 角色控制器组件，我们不用unity的Rigidbody来实现物理引擎的力的效果，我们使用CharacterController ---------------------------------------------（物体会产生碰撞，就会接触到其他物体）
        #endregion

        #region 角色控制器的参数
        public float originalHeight { get; protected set; }            // 初始角色控制器高度

        #region Slope Limit

        #endregion

        #region Step Offset

        #endregion

        #region Skin Width
        [SerializeField]
        //不同皮肤之间的宽度是不一样的
        public float skinOffset = 0f;
        #endregion

        #region Min Move Distance

        #endregion

        #region Center
        public Vector3 center => controller.center;    // 角色控制器中心点，可以在运行后的inspector窗口配置
        #endregion

        #region Radius
        
        public float radius => controller.radius;   // 角色控制器半径
        #endregion

        #region Height
        public float height => controller.height;    // 角色控制器当前高度（最高点到最低点距离 = height） 
        #endregion

        #endregion

        #endregion

        #region 碰撞检测下：
        //存储碰到的物体
        protected Collider[] m_contactBuffer = new Collider[10];     // 碰撞检测缓冲区，用于存储接触的碰撞体---------------------------------------------（物体会产生碰撞，就会接触到其他物体）
        #endregion

        #region 轨道状态下：
        protected CapsuleCollider m_collider;                          // 自定义胶囊碰撞器（用于自定义碰撞）===============================================（在上轨道的时候）
        protected Rigidbody m_rigidbody;                                // 刚体组件，用于物理模拟===============================================（在上轨道的时候）
        #endregion

        #region 渗透检测下：
        protected BoxCollider m_penetratorCollider;                    // 用于检测碰撞渗透的盒状碰撞器            ******************************************************（防止角色穿模）
        protected Collider[] m_penetrationBuffer = new Collider[32]; // 碰撞渗透检测缓冲区，用于存储穿透的碰撞体，******************************************************（防止角色穿模）
        #endregion

        #endregion

        #region 重力
        public float gravityMultiplier { get; set; } = 1f;            // 重力倍率
        #endregion

        #region 移动

        #region 位置

        #region 当前位置和上一帧位置的距离
        public float positionDelta { get; protected set; }            // 当前位置和上一帧位置的距离：用于检测悬崖是否可抓取
        #endregion

        #region 上一帧的位置
        public Vector3 lastPosition { get; set; }
        #endregion

        #region 实体当前位置（角色控制器中心加位置）
        public Vector3 position => transform.position + center;       //（因为碰撞器的位置是本地坐标(相对于 transform.position)）
        #endregion

        #region 未缩放时的碰撞体中心位置，忽略碰撞器缩放的实体位置（用于某些计算）

        /*
         原理：
		 position - transform.up * height * 0.5f + transform.up * originalHeight * 0.5f
		 ----------------------------------------
		 得到当前碰撞体的底部位置
												 --------------------------------------
												 加上一开始就记录的缩放器高度，从而得到未缩放时的碰撞体中心位置。
		 */

        public Vector3 unsizedPosition => position - transform.up * height * 0.5f + transform.up * originalHeight * 0.5f;
        #endregion

        #endregion

        #region 角色速度

        #region 当前速度
        public Vector3 velocity { get; set; }
        #endregion

        #region 当前水平速度（XZ平面速度）
        public Vector3 lateralVelocity
        {
            get { return new Vector3(velocity.x, 0, velocity.z); }
            set { velocity = new Vector3(value.x, velocity.y, value.z); }
        }
        #endregion

        #region 当前垂直速度（Y轴速度）
        public Vector3 verticalVelocity
        {
            get { return new Vector3(0, velocity.y, 0); }
            set { velocity = new Vector3(velocity.x, value.y, velocity.z); }
        }
        #endregion

        #endregion

        #region 移动倍率(当以后要添加buff加成的功能的时候，这里就是吃到buff后，赋值的地方)
        public float accelerationMultiplier { get; set; } = 1f;       // 加速度倍率

        public float topSpeedMultiplier { get; set; } = 1f;           // 最高速度倍率（可以控制所有的Entity的速度）

        public float decelerationMultiplier { get; set; } = 1f;       // 减速度倍率

        public float turningDragMultiplier { get; set; } = 1f;        // 转向阻力倍率
        #endregion

        #endregion

        #region 地形

        #region 轨道
        public bool onRails { get; set; }                              // 是否处于轨道（Spline轨迹）上

        public SplineContainer rails { get; protected set; }           // 当前进入的是那个轨道（Spline轨迹）

        #endregion

        #region 地面

        protected readonly float m_slopingGroundAngle = 20f;         // 斜坡角度阈值，判断是否处于斜坡，如果此时
        protected readonly float m_groundOffset = 0.1f;              // 地面检测偏移

        #region 地面信息
        public RaycastHit groundHit;                                 // 当前地面检测的碰撞信息

        public float lastGroundTime { get; protected set; }           // 上一次处于地面时间

        public bool isGrounded { get; protected set; } = true;        // 是否在地面上

        public float groundAngle { get; protected set; }               // 当前地面角度

        public Vector3 groundNormal { get; protected set; }            // 当前地面法线

        public Vector3 localSlopeDirection { get; protected set; }     // 当前地面的局部斜坡方向
        #endregion

        #endregion

        #endregion

        #region 实体类相关的各种事件的类
        public EntityEvents entityEvents;
        #endregion

        #endregion

        #region 成员方法

        #region 角色控制器

        #region 初始化角色控制器组件（CharacterController）
        // 初始化角色控制器组件（CharacterController）
        // 负责角色的基本移动、碰撞等物理交互
        protected virtual void InitializeController()
        {
            #region 第一步：得到CharacterController 组件
            // 获取当前物体上的 CharacterController 组件
            controller = GetComponent<CharacterController>();
            // 如果没有，就动态添加一个 CharacterController
            if (!controller)
            {
                controller = gameObject.AddComponent<CharacterController>();
            }
            #endregion

            #region 第二步：初始化 CharacterController 上的变量

            /*
				Slope Limit：爬坡最大角度
				Step Offset：爬梯最大高度
				Skin Width：皮肤厚度
				Min Move Distance：最小移动距离
				Center、Radius、Height：角色用于检测碰撞的胶囊体中心、半径、高
		     */
            //Inspector上看到的CharacterController脚本上的变量

            #region Slope Limit

            #endregion

            #region Step Offset

            #endregion

            #region skinWidth
            // skinWidth 表示碰撞器表面到实际碰撞检测边界的距离（防止卡住用的小偏移）
            controller.skinWidth = 0.005f;
            #endregion

            #region minMoveDistance
            // minMoveDistance 为最小移动距离（设为 0 表示即使移动非常小也会被检测到）
            controller.minMoveDistance = 0;
            #endregion

            #region center本地坐标

            #endregion

            #region Radius半径

            #endregion

            #region Height高度

            #endregion

            #endregion

            #region 第三步：记录角色控制器的初始高度（用于后续复位或高度调整）
            originalHeight = controller.height;
            #endregion
        }
        #endregion

        #region 调整角色控制器碰撞器高度，因为下蹲，匍匐都会改变gameObejct的宽高，所以要实时改变碰撞器的宽高
		public virtual void ResizeCollider(float height)
		{
		    // 计算新的高度和当前高度的差值
		    var delta = height - this.height;
		    // 修改角色控制器的高度
		    controller.height = height;
		    // 调整角色控制器的中心位置，使其根据高度变化自动平移
		    controller.center += Vector3.up * delta * 0.5f;
		}
        #endregion

        #endregion

        #region 碰撞检测

        /*
         碰撞检测：
     
         胶囊体投射检测：检测给定方向上（一般是前方）有没有碰到物体------------------拿起物体，前方有没有墙

         球形投射检测：  检测给定方向上（一般是上方或者下方）有没有碰到物体----------上方有没有物体(爬上悬崖)，下方有没有物体(落体)

         胶囊体检测：    检测胶囊体内的物体------------------------------------------碰撞检测
     
         盒状体检测：    检测盒状体内的物体------------------------------------------渗透检测

         胶囊体检测：    检测 比角色控制器略小 范围内的物体--------------------------开始爬上悬崖璧的前置检测条件之一

         踩踏检测：      检测 该碰撞体的stepOffset是否高于碰到的点-------------------踩踏敌人检测      
         */

        #region 踩踏检测
        /*
         * 脚能跨过的最大高度的坐标（底部位置，向上偏移了一点点的stepOffset，就是行走时可以跨过的最过高度，不能高于行走就会被阻挡）
         原理：
        		controller.stepOffset 是 Unity 中 CharacterController 组件的一个属性，用来设置角色在移动时能够自动跨越的最大台阶高度

				position - transform.up * height * 0.5f + transform.up * controller.stepOffset
        		---------------------------------------

				得到碰撞器的底部的坐标
        												---------------------------------------
        												得到步伐可以跨过的最大高度的坐标
         */
        public Vector3 stepPosition => position - transform.up * (height * 0.5f - controller.stepOffset);

        //判断一个点是否在实体能跳过的最高位置的坐标的下方
        public virtual bool IsPointUnderStep(Vector3 point) => stepPosition.y > point.y;	//--------------只要可以跨过的最大高度的坐标，高于传进来的点的坐标，就代表可以跨过
        #endregion

        #region 胶囊体投射检测：检测给定方向上（一般是前方）有没有碰到物体

        #region 胶囊体检测（无返回检测信息，只返回是否检测到碰撞）
        /// <summary>
        /// 
        /// </summary>
        /// <param name="direction">检测方向</param>
        /// <param name="distance">距离</param>
        /// <param name="layer">检测的层级</param>
        /// <param name="queryTriggerInteraction">要不要把【触发器 (Trigger)】当成实心碰撞体来检测？</param>
        /// <returns>是否有碰到碰撞体</returns>
        public virtual bool CapsuleCast(Vector3 direction, 
										float distance, 
										int layer = Physics.DefaultRaycastLayers,
										QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.Ignore)
		{
            /*
			 direction (Vector3)
								胶囊体投射的方向向量
								定义胶囊体要投射的路径方向
								说人话：传进来的是tranform.forward，一般就是gameObject的中心位置
			 distance (float)
								投射的最大距离
								胶囊体会沿着指定方向投射这么远的距离
								说人话：就是胶囊体的半径
			 out hitInfo (out RaycastHit)
								输出参数，包含碰撞信息
								如果发生碰撞，会填充碰撞点的详细信息（如碰撞点、碰撞体、法线等）
								使用 out _ 表示忽略这个返回值（C# 7.0+ 的弃元语法）
			 layerMask (int, 可选)
								指定要检测的层
								默认值是 DefaultRaycastLayers（默认碰撞层）
								可以使用位掩码来过滤特定层
			 queryTriggerInteraction (QueryTriggerInteraction, 可选)
								指定如何处理触发器(Trigger)碰撞体
								可选值：
								UseGlobal：使用全局设置（在Edit > Project Settings > Physics中设置）
								Ignore：忽略所有触发器
								Collide：像普通碰撞体一样检测触发器
			 */

            // 调用带有返回检测信息的方法，并忽略返回的hit信息
            return CapsuleCast(direction, distance, out _, layer, queryTriggerInteraction);
		}
        #endregion

        #region 胶囊体检测（返回检测信息，检测是否与其他物体发生碰撞）
        /// <summary>
        /// 球形从 中心位置 开始，沿“给定的方向”延伸 maxDistance，胶囊体变成了气垫，气垫的范围内检测。
        /// </summary>
        /// <param name="direction">检测方向</param>
        /// <param name="distance">距离</param>
        /// <param name="hit">击中的物体</param>
        /// <param name="layer">检测的层级</param>
        /// <param name="queryTriggerInteraction">要不要把【触发器 (Trigger)】当成实心碰撞体来检测？</param>
        /// <returns>检测到的碰撞器</returns>
        public virtual bool CapsuleCast(Vector3 direction, 
										float distance,
										out RaycastHit hit, 
										int layer = Physics.DefaultRaycastLayers,
										QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.Ignore)
		{
            #region 准备参数

            #region 计算胶囊体投射检测的起始位置
            var origin = position - direction * radius ;
            #endregion

            #region 计算偏移量（上下半球的球心相对于胶囊体中心的偏移量）
            var offset = transform.up * (height * 0.5f - radius);
            #endregion

            #region 计算胶囊体的上下半球的球心位置
            var top = origin + offset;
		    var bottom = origin - offset;
            #endregion

            #endregion

            #region 使用物理引擎进行胶囊体碰撞检测
            /*
             参数1：胶囊体的上半圆球心位置
             参数2：胶囊体的下半圆球形位置
             参数3：胶囊体半径
             参数4：扫描方向（胶囊体前进方向）
             参数5：输出参数，存储碰撞详情
             参数6：扫描最大距离（可选，默认 Mathf.Infinity；用 movement.magnitude 匹配移动步长更精准）
             参数7：层过滤掩码
             参数8：触发器交互规则（可选，默认 UseGlobal；可强制忽略 / 包含触发器）
             */
            return Physics.CapsuleCast(top, 
                                       bottom, 
                                       radius, 
                                       direction,
		                               out hit, 
                                       distance + radius, 
                                       layer, 
                                       queryTriggerInteraction);
            #endregion
        }
        #endregion

        #endregion

        #region 球形投射检测：  检测给定方向上（一般是上方或者下方）有没有碰到物体

        #region 球形检测（无返回检测信息，只返回是否检测到碰撞）
        public virtual bool SphereCast(Vector3 direction, 
									   float distance, 
									   int layer = Physics.DefaultRaycastLayers,
									   QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.Ignore)
		{
		    // 调用带有返回检测信息的方法，并忽略返回的hit信息
		    return SphereCast(direction, distance, out _, layer, queryTriggerInteraction);
		}
        #endregion

        #region 球形检测（返回检测信息，检测是否与其他物体发生碰撞）
        /// <summary>
        /// 球形从 圆心 开始，沿“给定的方向”延伸 maxDistance，圆形变成了胶囊体，胶囊体的范围内检测。
        /// </summary>
        /// <param name="direction">检测方向（这里是 -transform.up，即向下）。</param>
        /// <param name="distance">检测距离。就是检测范围</param>
        /// <param name="hit">输出参数，存储碰撞信息。</param>
        /// <param name="layer">指定检测的物理层（默认所有层）。</param>
        /// <param name="queryTriggerInteraction">是否检测触发器（默认忽略）。</param>
        /// <returns></returns>
        public virtual bool SphereCast(Vector3 direction, 
									   float distance,
									   out RaycastHit hit, 
									   int layer = Physics.DefaultRaycastLayers,
									   QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.Ignore)
		{
            #region 第一步：计算球形检测的有效距离（投射的距离）
            //减去实体的半径（radius），确保球形检测的范围是到实体边缘，而不是中心。
            var castDistance = Mathf.Abs(distance - radius);
            #endregion

            #region 第二步：使用物理引擎进行球形碰撞检测
            /*
			    参数1：Vector3 origin,          // 球形检测的起点
				参数2：float radius,            // 球形的半径
				参数3：Vector3 direction,       // 发射方向
				参数4：out RaycastHit hitInfo,  // 存储碰撞信息
				参数5：float maxDistance,       // 最大检测距离
				参数6：int layerMask,           // 检测的物理层
				参数7：QueryTriggerInteraction queryTriggerInteraction // 是否检测触发器
			 */
            return Physics.SphereCast(position, radius, direction, out hit, castDistance, layer, queryTriggerInteraction);
            #endregion
        }
        #endregion

        #endregion

        #region 检测与其他实体的重叠，用OverlapCapsuleNonAllocl来检测（物体会产生碰撞，就会接触到其他物体）---------------------------------------------（物体会产生碰撞，就会接触到其他物体）
        /// <summary>
        /// 根据CharacterController来生成一个胶囊碰撞器，来检测与其他碰撞器的碰撞
        /// </summary>
        /// <param name="result"></param>
        /// <param name="skinOffset">皮肤偏移量</param>
        /// <returns></returns>
        public virtual int OverlapEntity(Collider[] result, float skinOffset = 0)
		{
            #region 目的：生成一个胶囊碰撞体，范围比角色控制器更大的碰撞检测范围

            /*
            生成一个胶囊体：
                            半径
                            两个中心点
             */

            #region 半径

            #region 计算接触偏移量
            /*
                计算接触偏移量（包括碰撞器的皮肤宽度和默认的接触偏移量）
                controller.skinWidth：确保角色表面与角色控制器之间有微小间隙，防止抖动或卡顿。(是在controller外面再包裹一层)
                skinOffset：皮肤宽度
                Physics.defaultContactOffset：Unity物理引擎的全局参数，控制碰撞体之间的“默认接触距离”。
             */
            var contactOffset = controller.skinWidth + skinOffset + Physics.defaultContactOffset;
            #endregion

            #region 计算偏移后半径的长度
            //计算重叠半径（包括胶囊碰撞器(角色控制器)的半径和接触偏移量）
            var overlapsRadius = radius + contactOffset;
            #endregion

            #endregion

            #region 两个中心点

            #region 计算高度偏移量
            /*
            方法1：
            var offset = (height + contactOffset)  - (height + contactOffset) * 0.5f 
                       = height * 0.5f + contactOffset * 0.5f
			 */
            var offset = (height + contactOffset) * 0.5f - overlapsRadius;

            /*
             方法2：
            var offset = height * 0.5f + contactOffset
             */
            //var offset = height * 0.5f + contactOffset;
            #endregion

            #region 计算胶囊碰撞器(角色控制器)的顶部位置（是球心位置，碰撞检测范围的上半圆圆心，比原来的上升了一点）
            /*
            var top = position + Vector3.up * offset;
                    = position + height * 0.5f + contactOffset * 0.5f
             */
            var top = position + Vector3.up * offset;
            #endregion

            #region 计算胶囊碰撞器(角色控制器)的底部位置（是球心位置，碰撞检测范围的下半圆圆心，比原来的下降了一点）
            /*
            var bottom = position + Vector3.down * offset;
                       = position - height * 0.5f - contactOffset * 0.5f
             */
            var bottom = position + Vector3.down * offset;
            #endregion

            #endregion

            #endregion

            #region 使用Physics.OverlapCapsuleNonAlloc来检测与其他实体的重叠，返回重叠的实体数量

            /*
             int Physics.OverlapCapsuleNonAlloc(
                                                    Vector3 point0,    // 胶囊体一端的球体中心坐标
                                                    Vector3 point1,    // 胶囊体另一端的球体中心坐标
                                                    float radius,      // 胶囊体半径
                                                    Collider[] results, // 预先分配的数组，用于存储结果

                                                    int layerMask = Physics.AllLayers, // 可选：检测的碰撞体层
                                                    QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal // 是否检测触发器
                                                );
             */

            return Physics.OverlapCapsuleNonAlloc(top, bottom, overlapsRadius, result);
            #endregion
        }
        #endregion

        #region 检测与其他实体的重叠，用OverlapBoxNonAlloc来检测     （防止角色穿模）******************************************************（防止角色穿模）

        #region 初始化用于碰撞渗透检测的盒碰撞器（辅助碰撞检测）******************************************************（防止角色穿模）
        /*
         CharacterController有两层，第一层是 controller.skinWidth + controller.radius
                                    第二层是 controller.skinWidth
         其他物体进入 第一层 和 第二层 之间，CharacterController是不会把 其挂载的gameObject推开
                 进入           第二层 之内，CharacterController    会把 其挂载的gameObject推开（但是注意，只有在controller.Move()，controller检测到有物体进入第二层之内，才会修正及时位置(俗话就是说在还没有赋值位置的时候，及时推开，然后才赋值位置)
                                                                                                 所以一旦没有controller.Move()，而是播放动画产生了位移，或者是脚本控制gameObject位移，就会导致不会触发controller的位置修正）
         综上我们要自己添加一个可以每一帧都能进行位置修正的Collider
         */
        //这个盒碰撞器的作用是检测角色是否与其它物体相交（“穿模”检测）
        protected virtual void InitializePenetratorCollider()
        {
            #region 第一步：动态添加 BoxCollider
            m_penetratorCollider = gameObject.AddComponent<BoxCollider>();
            #endregion

            #region 第二步：计算碰撞盒的 X长度 Z长度 Y长度

            #region X、Z长度
            //（直径 = 半径 * 2，减去 skinWidth 避免干扰）
            var xzSize = radius * 2f - controller.skinWidth;
            #endregion

            #region Y长度

            #endregion

            #endregion

            #region 第三步：初始化 

            #region 碰撞盒 的 长宽高
            // 设置盒碰撞器尺寸：XZ 平面是计算好的直径，高度减去stepOffset(最大的台阶通过大小)
            m_penetratorCollider.size = new Vector3(xzSize, height - controller.stepOffset, xzSize);
            #endregion

            #region 碰撞盒 的 中心位置
            //在角色中心的基础上向上偏移 stepOffset 一半
            m_penetratorCollider.center = center + Vector3.up * controller.stepOffset * 0.5f;
            #endregion

            #endregion

            #region 第四步：设置为触发器模式（不产生物理碰撞，只检测重叠）
            m_penetratorCollider.isTrigger = true;
            #endregion
        }
        #endregion

        #region 检测与其他实体的重叠，用OverlapBoxNonAlloc来检测******************************************************（防止角色穿模）
        //该函数用于处理碰撞体的穿透修正，就是碰到别的东西给反推回来（一般是用到：你想想看看你之前写过的贪吃蛇，经常卡入墙中，然后蛇就会穿墙了，用这个代码就会防止“当角色或物体因速度过快或物理引擎精度问题卡入其他碰撞体时，用此函数计算修正向量，手动调整位置。”）
        /*
                 注意事项：
                  1、性能
                  此函数是底层计算，频繁调用（如每帧处理多个碰撞体）可能影响性能，建议仅在必要时使用（如检测到 OverlapBox 后）
                  2、旋转和位置
                  必须传入世界坐标下的位置和旋转，否则计算结果错误。
                  3、触发器（Trigger）
                  如果 colliderB 是触发器（isTrigger=true），ComputePenetration 仍会返回 true（穿透存在），但物理引擎不会自动解决碰撞。需手动处理。
                  4、复合碰撞体
                  对于父物体下的多个碰撞体（如角色由多个 BoxCollider 组成），需分别检测每个子碰撞体。
         */
        protected virtual void HandlePenetration()
        {
            #region 第一步：获取碰撞体的x,y,z的一半，用于之后的“Physics.ComputePenetration”和“Physics.OverlapBoxNonAlloc”

            #region 1、获取盒碰撞器的半尺寸

            #region ①获取x，y，z的一半
            // 获取盒碰撞器在 X/Z 平面的半宽
            var xzSize = m_penetratorCollider.size.x * 0.5f;
            // 获取盒碰撞器在 Y 方向的半高（考虑 stepOffset 的一半）
            var ySize = (height - controller.stepOffset * 0.5f) * 0.5f;
            #endregion

            #region ②用向量装
            var halfExtents = new Vector3(xzSize, ySize, xzSize);
            #endregion

            #endregion

            #region 2、盒碰撞器的中心点（向上偏移 stepOffset 一半）
            var origin = position + Vector3.up * controller.stepOffset * 0.5f;
            #endregion

            #endregion

            #region 第二步：检测所有与盒碰撞器重叠的物体，忽略触发器

            /*
             public static int OverlapBoxNonAlloc(
                                                    Vector3 center,          // 盒子的中心点
                                                    Vector3 halfExtents,     // 盒子在每个维度上的半长（即尺寸的一半）
                                                    Collider[] results,      // 用于存储结果的数组（需预先分配）
                                                    Quaternion orientation = Quaternion.identity, // 盒子的旋转角度（默认无旋转）

                                                    int layerMask = Physics.AllLayers,           // 层掩码，用于筛选检测的碰撞体（默认检测所有层）
                                                    QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal // 是否检测触发器（默认使用全局设置）
                                                );
             */

            var overlaps = Physics.OverlapBoxNonAlloc(
                                                        origin,
                                                        halfExtents,
                                                        m_penetrationBuffer,
                                                        Quaternion.identity,

                                                        Physics.DefaultRaycastLayers,
                                                        QueryTriggerInteraction.Ignore
                                                     );
            #endregion

            #region 第三步：遍历所有重叠的碰撞体
            for (int i = 0; i < overlaps; i++)
            {
                #region 第四步：排除触发器、自身，并且只在静止或与平台接触时处理
                if (!m_penetrationBuffer[i].isTrigger && m_penetrationBuffer[i].transform != transform &&
                    (lateralVelocity.sqrMagnitude == 0 || m_penetrationBuffer[i].CompareTag(GameTags.Platform)))
                {
                    #region 第五步：检测两个碰撞体是不是有重叠
                    /*
					 bool ComputePenetration(
												Collider colliderA, Vector3 world_positionA, Quaternion world_rotationA,
												Collider colliderB, Vector3 world_positionB, Quaternion world_rotationB,
												out Vector3 direction, out float distance
											);
					 colliderA 和 colliderB：要检测穿透的两个碰撞体（可以是 BoxCollider、SphereCollider、CapsuleCollider 等）。
											 colliderA 通常是调用者的碰撞体（如角色控制器），colliderB 是场景中检测到的重叠碰撞体。
					 参数1，2，3：colliderA的碰撞体、世界坐标系下的位置、世界坐标系下的旋转；
					 参数4，5，6：colliderB的碰撞体、世界坐标系下的位置、世界坐标系下的旋转；
					 参数7：输出参数，表示分离两个碰撞体的方向向量（单位向量）。方向是从 colliderA 指向 colliderB 的外部，即 colliderA 需要沿此方向移动以脱离 colliderB
					 参数8：输出参数，表示分离两个碰撞体所需的最小距离（即穿透深度）。沿 direction 移动 distance 即可完全分离两个碰撞体。
					 返回值：true：如果两个碰撞体发生穿透（重叠）。
						     false：如果两个碰撞体未重叠（此时 direction 和 distance 无意义）
					 */
                    if (Physics.ComputePenetration(
                                                    m_penetratorCollider, position, Quaternion.identity,
                                                    m_penetrationBuffer[i], m_penetrationBuffer[i].transform.position, m_penetrationBuffer[i].transform.rotation,
                                                    out var direction,
                                                    out float distance
                                                  ))
                    {
                        #region 第六步：只保留水平方向的推离（避免角色被垂直方向顶飞）
                        //使用 normalized 确保水平推离距离一致（即使原始 direction 有斜向分量）。
                        var pushDirection = new Vector3(direction.x, 0, direction.z).normalized;
                        #endregion

                        #region 第七步：直接把角色位置沿推离方向移动（修正穿透）
                        transform.position += pushDirection * distance;
                        #endregion
                    }
                    #endregion
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 判断实体碰撞器是否能放入指定位置（是否与其他碰撞体重叠）
        public virtual bool FitsIntoPosition(Vector3 position)
        {
            #region 第一步：计算调整后的半径
            //实际半径 = 让碰撞体半径 - 皮肤宽度
            var radius = controller.radius - controller.skinWidth;
            #endregion

            #region 第二步：计算胶囊体上下中心的偏移量
            var offset = height * 0.5f - radius;
            #endregion

            #region 第三步：确定胶囊体的顶部和底部位置
            var top = position + Vector3.up * offset;
            var bottom = position - Vector3.up * offset;
            #endregion

            #region 检测碰撞
            /*
             参数：
                top, 胶囊体的上球心
                bottom：胶囊体的下球心。
                radius：胶囊体的半径。
                Physics.DefaultRaycastLayers：检测所有默认碰撞层（可配置）。
                QueryTriggerInteraction.Ignore：忽略触发器（Trigger）碰撞体。
                返回值：返回 true 表示无碰撞（即可以放入），
                             false 表示有碰撞（即无法放入）。
             */
            return !Physics.CheckCapsule(top,
                                         bottom,
                                         radius,
                                         Physics.DefaultRaycastLayers,
                                         QueryTriggerInteraction.Ignore);
            #endregion
        }
        #endregion

        #endregion

        #region 重力
        //应用重力加速度（仅在空中时生效）（基本上可以认为每一帧都调用）
        public virtual void Gravity(float gravity)
        {
            #region 先判断是不是在地面

            #region 不在
            if (!isGrounded)//没有接触地面（在空中）
            {
                #region 给垂直速度 verticalVelocity 叠加重力向量（Vector3.down）
                //   参数：gravityMultiplier 用于调整重力强度
                verticalVelocity += Vector3.down * gravity * gravityMultiplier * Time.deltaTime;
                #endregion
            }
            #endregion

            #region 在
            else
            {

            }
            #endregion

            #endregion
        }

        #region 将角色吸附到地面（防止悬空）

        /*
         
        第一帧：是idle状态
                player的update执行了HandleStates()；   
                                    HandleController();
                                    HandleSpline(); 
				                    HandleGround();判断了本帧不能继续在地面上了，就调用  HandleHighLedge 给player一个速度（让其可以从悬崖边慢慢滑动）
        第二帧：
                player的update执行了HandleStates()；   
                                    HandleController();
                                    HandleSpline(); 
				                    HandleGround();判断了本帧player下面没有地面了，就调用ExitGround ，player标记为离开地面
        第三帧：
                player的update执行了HandleStates();idleStates的onStep(),Fall()检测到了player下降，转变为Fall的动画
                                    HandleController();
                                    HandleSpline(); 
				                    HandleGround();
         */

        //因为Gravity方法是在gameObject不在地面的时候在触发，所以需要该函数给gameObject在地面时添加一个无时无刻都存在的向下的力
        public virtual void SnapToGround(float force)
        {
            #region 只有接触地面，且垂直速度是向下的（y <= 0）才生效
            if (isGrounded && (verticalVelocity.y <= 0))
            {
                // 将垂直速度设置为一个恒定向下的力（防止离地浮空）
                verticalVelocity = Vector3.down * force;
            }
            #endregion
        }
        #endregion

        #endregion

        #region 移动

        #region 处理玩家移动--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------这个是最终控制玩家移动的代码
        protected virtual void HandleController()
        {
            #region 判断角色控制器的是否开启

            #region 是,就用角色控制器来控制玩家移动
            if (controller.enabled)
            {
                controller.Move(velocity * Time.deltaTime);
                return;
            }
            #endregion

            #region 不是，就用传统办法来控制玩家移动
            transform.position += velocity * Time.deltaTime;
            #endregion

            #endregion
        }
        #endregion

        #region 加速：根据输入的方向平滑加速移动
        /*
         原理：
                因为 物体“forward方向”上的速度 变到“目标方向”上的速度，
                     就可以根据平行四边形法则，将“forward方向”的速度分解为“目标方向”
                                                                            “转向方向”
                    然后就可以通过，不断增大“forward方向”上的速度
                                        减小“转向方向”上的速度
                    就可以实现“forward方向”慢慢变到“目标方向”
         */
        /// <summary>
        /// 
        /// </summary>
        /// <param name="direction">目标移动方向（单位向量，且是水平方向）</param>
        /// <param name="turningDrag">转向阻力系数（控制转向时速度损失）</param>
        /// <param name="acceleration">加速度值</param>
        /// <param name="topSpeed">理论最高速度</param>
        public virtual void Accelerate(Vector3 direction, float turningDrag, float acceleration, float topSpeed)
        {
            #region 第一步：判断方向是否有效（检查输入方向是否为零向量）

            #region 有效
            if (direction.sqrMagnitude > 0) //sqrMagnitude比magnitude性能更高
            {
                #region 第二步：计算“目标方向”上的投影速度

                #region 1、计算“forward方向”上的速度 在“目标方向”上的投影（标量）
                var speed = Vector3.Dot(direction, lateralVelocity);
                #endregion

                #region 2、计算“forward方向”上的速度 在“目标方向”上的速度（矢量）
                var newVelocity = direction * speed;
                #endregion

                #endregion

                #region 第三步：用平行四边形法则，计算“转向方向”上的速度
                /*
                 因为：lateralVelocity = velocity + turningVelocity，
                        且
                       velocity · turningVelocity = 0

                 所以可以用公式：turningVelocity = lateralVelocity - velocity 直接得到完全垂直于 direction 的向量。
                 */
                var turningVelocity = lateralVelocity - newVelocity;
                #endregion

                #region 第四步：改变两个方向上的标量

                #region “目标方向”

                #region 1、计算“目标方向”上的最大允许速度（考虑速度倍率）
                var targetTopSpeed = topSpeed * topSpeedMultiplier;
                #endregion

                #region 2、根据当前“forward方向”，判断是否可以加速

                #region 是
                //如果当前速度未达最大速度，或，当前速度与目标方向相反，则加速
                if (lateralVelocity.magnitude < targetTopSpeed || speed < 0)
                {
                    #region 增加速度
                    //受加速度倍率和时间影响
                    speed += acceleration * accelerationMultiplier * Time.deltaTime;
                    #endregion

                    #region 限制速度在[-最大速度, 最大速度]范围内
                    speed = Mathf.Clamp(speed, -targetTopSpeed, targetTopSpeed);
                    #endregion
                }
                #endregion

                #region 否
                else
                {

                }
                #endregion

                #endregion

                #endregion

                #region “转向方向”

                #region 3、计算“转向方向”的速度应该减少多少
                //（根据转向阻力系数和时间增量）
                var turningDelta = turningDrag * turningDragMultiplier * Time.deltaTime;
                #endregion

                #endregion

                #endregion

                #region 第四步：标量变矢量

                #region “目标方向”
                newVelocity = direction * speed;
                #endregion

                #region “转向方向”
                //将转向速度平滑减小到0，实现自然转向过渡
                turningVelocity = Vector3.MoveTowards(turningVelocity, Vector3.zero, turningDelta);
                #endregion

                #endregion

                #region 第五步：速度合成
                // 更新横向速度为目标方向速度与转向速度之和
                lateralVelocity = newVelocity + turningVelocity;
                #endregion
            }
            #endregion

            #region 无效

            #endregion

            #endregion
        }
        #endregion

        #region 减速：平滑减速，速度逐渐趋近于 0（水平速度减速）
        /// <summary>
        /// 
        /// </summary>
        /// <param name="deceleration">减速速率</param>
        public virtual void Decelerate(float deceleration)
        {
            #region 第一步：计算本帧应该减多少速度
            // 计算本帧的减速度（decelerationMultiplier 可用于调节全局减速效果）
            var delta = deceleration * decelerationMultiplier * Time.deltaTime;
            #endregion

            #region 第二步：根据“每帧应该减多少速度”来实现减速
            // 将 lateralVelocity（水平速度向量）逐渐插值到 Vector3.zero（完全停止）
            // 第三个参数是本帧允许的最大速度变化量
            lateralVelocity = Vector3.MoveTowards(lateralVelocity, Vector3.zero, delta);
            #endregion
        }
        #endregion

        #region 转向

        #region 让角色立即朝向某个方向（瞬间转向：比如被怪物碰到，就立即转向怪物）
        public virtual void FaceDirection(Vector3 direction)
        {
            #region 第一步：如果方向向量有效（不是零向量）
            if (direction.sqrMagnitude > 0)
            {
                #region 第二步：生成一个面向 direction 方向的旋转（保持世界Y轴为上）
                // 参数1：定义旋转后的“正前方”（局部空间的 +z 轴，应该只想给定的方向）。
                // 参数2：定义旋转后的“上方向”（局部空间的 +y 轴，应尽量对齐Vector3.up）。
                var rotation = Quaternion.LookRotation(direction, Vector3.up);
                #endregion

                #region 第三步：直接设置物体的旋转
                transform.rotation = rotation;
                #endregion
            }
            #endregion
        }
        #endregion

        #region 让角色按一定旋转速度朝向某个方向（平滑转向）
        public virtual void FaceDirection(Vector3 direction, float degreesPerSecond)
        {
            #region 第一步：必须是有效的方向
            if (direction != Vector3.zero)
            {
                #region 第二步：当前旋转角度
                var rotation = transform.rotation;
                #endregion

                #region 第三步：目标旋转
                var target = Quaternion.LookRotation(direction, Vector3.up);
                #endregion

                #region 第四步：每帧（本帧）允许的最大旋转角度（受 Time.deltaTime 影响）
                var rotationDelta = degreesPerSecond * Time.deltaTime;
                #endregion

                #region 第五步：按最大旋转速度逐渐逼近目标旋转
                transform.rotation = Quaternion.RotateTowards(rotation, target, rotationDelta);
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 记录位置变化，用于计算位移
        protected virtual void HandlePosition()
        {
            #region 计算当前位置与上一帧位置的距离（位移长度）
            positionDelta = (position - lastPosition).magnitude;
            #endregion

            #region 更新上一帧位置
            lastPosition = position;
            #endregion
        }
        #endregion

        #endregion

        #region 地形

        #region 轨道

        //Entity的Update中，每一帧调用Entity.HandleSpline来检测有没有进入轨道
        //          ↓
        //有进入轨道：调用Entity.EnterRail（第一次进入轨道，Entity.EnterRail中会把hit到的gameObject赋值给Entity.rails变量）
        //          ↓
        //Entity.EnterRail调用entityEvents.OnRailsEnter.Invoke
        //          ↓
        //entityEvents.OnRailsEnter.Invoke调用Player.StartGrind()
        //          ↓
        //Player.StartGrind()调用states.Change<RailGrindPlayerState>()
        //          ↓
        //RailGrindPlayerState调用player.UseCustomCollision

        #region 每一帧都在检测是否 player 在轨道上  ===============================================（在上轨道的时候）
        //处理轨道（Spline）上的逻辑
        protected virtual void HandleSpline()
        {
            #region 第一步：计算最大检测距离distance，给之后的球形碰撞器用
            //这个是因为 不是所有的实体都是上半身和下半身一样高的
            var distance = (height * 0.5f) + height * 0.5f;
            #endregion

            #region 第二步：检测一下，向下的distance距离里面有没有轨道

            #region 有
            if (SphereCast(-transform.up, distance, out var hit) 
                && hit.collider.CompareTag(GameTags.InteractiveRail)) //调用 SphereCast 方法，从实体位置向下（-transform.up）发射一个球形检测。
            {
                #region 第三步：判断是否没在轨道上且在下落

                #region 是
                if (!onRails && verticalVelocity.y <= 0)
                {
                    //进入轨道
                    EnterRail(hit.collider.GetComponent<SplineContainer>());
                }
                #endregion

                #region 不是

                #endregion

                #endregion
            }
            #endregion

            #region 没有
            else //否则退出轨道
            {
                ExitRail();
            }
            #endregion

            #endregion
        }
        #endregion

        #region 进入轨道状态
        protected virtual void EnterRail(SplineContainer rails)
        {
            #region 第一步：检测角色是否在轨道

            #region 不在
            // 只有当前不在轨道状态时才执行
            if (!onRails)
            {
                #region 第二步：标记角色进入轨道模式
                onRails = true;
                #endregion

                #region 第三步：保存当前轨道数据引用
                this.rails = rails;
                #endregion

                #region 第四步：触发“进入轨道”的事件（例如锁定角色移动方向）
                entityEvents.OnRailsEnter.Invoke();
                #endregion
            }
            #endregion

            #region 在
            else
            {

            }
            #endregion

            #endregion
        }
        #endregion

        #region 退出轨道状态
        public virtual void ExitRail()
        {
            #region 第一步：检测角色是否在轨道
 
            #region 在
            if (onRails)
            {
                //只有当前在轨道状态时才执行

                #region 第二步：标记角色不在轨道模式
                onRails = false;
                #endregion

                #region 第三步：触发“退出轨道”的事件（恢复自由移动）
                entityEvents.OnRailsExit.Invoke();
                #endregion
            }
            #endregion

            #region 不在


            #endregion

            #endregion
        }
        #endregion

        #region 轨道碰撞相关

        #region 启用或禁用自定义碰撞，禁用角色控制器，启用自定义碰撞组件

        /*
         因为CharacterController 内部其实自带了一套：
                                                    隐形胶囊碰撞
                                                    隐形刚体逻辑
                                                    能被射线检测到
                                                    能触发 OnControllerColliderHit
         CharacterController 没有 Trigger 模式，也不能只当触发器用。

         而我们要让player在轨道上能畅通无阻的滑行（即使不加 CharacterController 或 Rigidbody和CapsuleCollider，player也能在轨道上滑行，只是为了原因2：player 在player controller.enabled = false时，不会执行update里的检测）

         原因1：
         所以我们要在轨道上时关闭CharacterController，然后新建一个Rigidbody和CapsuleCollider （为什么这两个都要呢？因为  Unity 物理检测必须靠 “刚体 + 碰撞体” 才能正常工作。
        
         原因2：
         Entity<T>类在 update中  需要player有controller.enabled = true，而进入轨道了controller.enabled = false了 
         而又不能修改代码，让player controller.enabled = false进行 还可以使用各种OverlapCapsule、CapsuleCast、碰撞检测、触发器检测
         所以就  新建一个Rigidbody和CapsuleCollider  让 controller.enabled = false 且  m_collider == null 的情况下，不会进入各种检测

         m_rigidbody.isKinematic = true; 让rigidbody不会参于物理检测，不然开起来的话，player会在（0.9 - 1）的轨道上，因为不做位置修正了，导致player甩出轨道
         m_collider.enabled = false; 
         */

        public virtual void UseCustomCollision(bool value)
        {
            #region 第一步：开启/关闭角色控制器
            /*
             它会干扰轨道移动
             它自带碰撞，会让角色粘在墙上
             */
            controller.enabled = !value;
            #endregion

            #region 第二步：关闭/开启角色控制器
            if (value)
            {
                InitializeCollider();
                InitializeRigidbody();
            }
            else
            {
                Destroy(m_collider);
                Destroy(m_rigidbody);
            }
            #endregion
        }
        #endregion

        #region 在使用轨道的时候，要使用的初始化函数

        #region 初始化刚体组件（Rigidbody）
        // 使用轨道的时候就激活，用于与物理系统交互，这里设置为运动学模式（不受物理力影响）
        protected virtual void InitializeRigidbody()
        {
            #region 第一步：动态添加 Rigidbody
            m_rigidbody = gameObject.AddComponent<Rigidbody>();
            #endregion

            #region 第二步：设置为 Kinematic（运动学刚体，不受重力和物理力作用）
            m_rigidbody.isKinematic = true;
            #endregion
        }
        #endregion

        #region 初始化胶囊碰撞器（CapsuleCollider）
        // 用于自定义的碰撞检测逻辑（比如 Overlap 检查），默认禁用，到了使用轨道的时候就激活
        protected virtual void InitializeCollider()
        {
            #region 第一步：动态添加 CapsuleCollider
            m_collider = gameObject.AddComponent<CapsuleCollider>();
            #endregion

            #region 第二步：初始化CapsuleCollider
            // 高度与 CharacterController 保持一致
            m_collider.height = controller.height;

            // 半径与 CharacterController 保持一致
            m_collider.radius = controller.radius;

            // 中心点与 CharacterController 保持一致
            m_collider.center = controller.center;
            #endregion

            #region 第三步：设置为触发器（不产生物理碰撞，只检测）
            m_collider.isTrigger = true;
            #endregion

            #region 第四步：默认禁用（只在需要的时候启用）
            m_collider.enabled = false;
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #endregion

        #region 地面

        #region 评估是否符合着陆条件（在“＞最大斜坡”的地板上，不算是着陆）

        protected virtual bool EvaluateLanding(RaycastHit hit)//着陆的时候才调用该方法判断
        {
            #region 判断该角色能不能“着陆”

            //注意因为是用整个球形碰撞体去检测
            //所以碰撞点可以是被球形碰撞体的任何地方触发
            //所以我们要检测碰撞点，推出能不能着陆

            //slopeLimit是坡度的最大限制角度
            //hit.normal 是 碰撞点表面的法线向量
            //根据数学知识：Vector3.Angle(hit.normal, Vector3.up)就是hit所在的斜坡的坡度

            //所以如果： 该角色圆形碰撞器触碰到了该gameObject的点，就要判断
            //                                                              ①player能跳过去
            //                                                              ②player能上这个坡度
            return IsPointUnderStep(hit.point) && Vector3.Angle(hit.normal, Vector3.up) < controller.slopeLimit;
            #endregion
        }
        #endregion

        #region 进入地面状态（角色刚刚落地时调用）
        protected virtual void EnterGround(RaycastHit hit)
        {
            #region 第一步：判断角色之前是否在地面

            #region 不是
            //只有当前不是地面状态时才执行（防止重复触发）
            if (!isGrounded)
            {
                #region 第二步：记录当前地面的射线检测信息（位置、法线等）
                groundHit = hit;
                #endregion

                #region 第三步：标记角色已经在地面上
                isGrounded = true;
                #endregion

                #region 第四步：触发“进入地面”的事件（例如播放落地动画、音效）
                entityEvents.OnGroundEnter?.Invoke();
                #endregion
            }
            #endregion

            #region 是

            #endregion

            #endregion
        }
        #endregion

        #region 离开地面状态（角色刚刚离开地面时调用）
        protected virtual void ExitGround()
        {
            #region 第一步：判断角色之前是否在地面

            #region 是
            //只有当前在地面状态时才执行
            if (isGrounded)
            {
                #region 第二步：标记角色不在地面
                isGrounded = false;
                #endregion

                #region 第三步：解除与地面的父子关系（如果站在移动平台上，需要解绑）
                transform.parent = null;
                #endregion

                #region 第四步：记录离开地面的时间（可能用于跳跃缓冲或着陆判断）
                lastGroundTime = Time.time;
                #endregion

                #region 第五步：限制垂直速度：
                //如果正在向下运动，不改变（置0，因为离开地面做自由落体运动的初速度是0）；
                //如果有向上的速度，则保留（防止离地瞬间速度异常）
                verticalVelocity = Vector3.Max(verticalVelocity, Vector3.zero);
                #endregion

                #region 第六步：触发“离开地面”的事件
                entityEvents.OnGroundExit?.Invoke();
                #endregion
            }
            #endregion

            #region 不是
            else
            {

            }
            #endregion

            #endregion
        }
        #endregion

        #region 处理角色与地面的检测与相关逻辑
        protected virtual void HandleGround()
        {
            #region 如果角色在轨道模式（onRails）下，不做地面检测
            if (onRails) return;
            #endregion

            /*
             
            第一步：先向下检测，有没有检测到地面

            第二步：如果有检测到，  就
                                       ①上一帧就在空中，
                                         判断当前帧能不能着陆（检测到的点，在CharactarController的stepOff之下
                                                               且
                                                               斜面坡度小于CharactarController的最大坡度限制）：
                                       ②上一帧就在地面，
                                         判断当前帧能不能着陆（检测到的点，）
                                                        
                    如果没有检测到，就
                                      调用ExitGround
                                       
            */

            #region 距离计算：角色半高 + 地面检测的额外偏移量
            var distance = (height * 0.5f) + m_groundOffset;
            #endregion

            #region 向下发射球体射线检测地面

            #region 有，（角色的垂直速度 ≤ 0（下落或静止状态）”且“向下球体检测有检测到物体”）
            if (SphereCast(Vector3.down, distance, out var hit) 
                           && verticalVelocity.y <= 0)
            {
                #region 上一帧不在地面
                if (!isGrounded)
                {
                    #region 判断是否满足落地条件

                    #region 满足
                    if (EvaluateLanding(hit))
                    {
                        // 进入地面状态
                        EnterGround(hit);
                    }
                    #endregion

                    #region 不满足，就是 “很陡的斜坡”或“悬崖边缘”
                    else
                    {
                        // 可能是高台边缘，特殊处理
                        HandleHighLedge(hit);
                    }
                    #endregion

                    #endregion
                }
                #endregion

                #region 上一帧在地面
                else
                {
                    #region 检测到的点，是否满足 低于 CharactarController的stepPosition的下面

                    #region 是
                    if (IsPointUnderStep(hit.point)
                       && !hit.transform.CompareTag(GameTags.Player))
                    {
                        #region 第一步：更新地面信息（比如接触点、法线等）
                        UpdateGround(hit);
                        #endregion

                        #region 第二步：如果地面坡度角度超过允许值
                        if (Vector3.Angle(hit.normal, Vector3.up) >= controller.slopeLimit)
                        {
                            // 处理坡度限制（可能是滑落或停止移动）
                            HandleSlopeLimit(hit);
                        }
                        #endregion
                    }
                    #endregion

                    #region 不是
                    else
                    {
                        #region 不在台阶下方，则可能是角色在高台边缘
                        HandleHighLedge(hit);
                        #endregion
                    }
                    #endregion

                    #endregion
                }
                #endregion
            }
            #endregion

            #region 没有
            else
            {
                #region 射线未检测到地面，则视为离开地面
                ExitGround();
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 更新地面相关数据（每帧更新站立地面的法线、坡度等信息）
        protected virtual void UpdateGround(RaycastHit hit)
        {
            // 只有当前处于地面状态时才执行
            if (isGrounded)
            {
                #region 更新地面射线检测信息
                groundHit = hit;
                #endregion

                #region 记录地面法线（用于计算坡度方向）
                groundNormal = groundHit.normal;
                #endregion

                #region 计算当前地面的坡度角（与世界Y轴的夹角）
                groundAngle = Vector3.Angle(Vector3.up, groundHit.normal);
                #endregion

                #region 计算本地的坡度方向（把法线，水平投影后的方向，就是坡度方向）
                //为什么忽略 Y 分量？
                //因为我们只关心：斜坡的水平倾斜方向
                //以便：将角色的水平移动速度投影到 localSlopeDirection 上，实现沿斜坡自然移动。控制角色沿斜坡下滑或上坡。
                //      根据斜坡方向调整角色的旋转（例如，角色模型贴合斜坡表面），调整角色对齐斜坡的方向（如第三人称角色的朝向）。
                //至于y分量：Y 分量（法线的垂直部分）仅表示斜坡的坡度角度（已通过 groundAngle 计算，只后体现在groundAngle），不影响水平移动方向
                localSlopeDirection = new Vector3(groundNormal.x, 0, groundNormal.z).normalized;
                #endregion

                #region 如果地面是平台（tag = Platform），让角色成为平台的子物体，跟随平台移动
                // 否则取消父子关系
                transform.parent = hit.collider.CompareTag(GameTags.Platform) ? hit.transform : null;
                #endregion
            }
        }
        #endregion

        #endregion

        #region 斜坡

        #region 判断实体是否在斜坡上
        public virtual bool OnSlopingGround()
        {
            #region 判断 实体接触地面并且地面角度大于斜坡的角度阈值

            #region 是
            if (isGrounded && groundAngle > m_slopingGroundAngle)
            {
                #region 从当前实体位置沿着正下方发射射线进行检测

                /*
				 transform.position: 射线起点（实体位置）
				 -transform.up: 射线方向（实体正下方）
				 out var hit: 输出参数，存储射线命中信息
				 height * 2f: 射线长度（实体高度的两倍）
				 Physics.DefaultRaycastLayers: 检测默认的物理层，
															     原理：
									    								一共有32层，32的二进制即1111 1111 1111 1111
																		所以我们可以这样子：每一位代表一层
																		而Physics.DefaultRaycastLayers的默认值是~0（~0意思就是按位取反0，即所有二进制位为1），即1111 1111 1111 1111
																		注意：系统会自动排除 Ignore Raycast 层（默认 Layer 2），即~0 & ~(1 << 2)
																		所以以后你想只检测那一层，就（1 << 8, 即0000 0000 0000 0001 左移变 0000 0001 0000 0000）
				 QueryTriggerInteraction.Ignore: 忽略触发器碰撞体
				 */

                #region 有物体命中
                if (Physics.Raycast(transform.position,
                                    -transform.up,
                                    out var hit,
                                    height * 2f,
                                    Physics.DefaultRaycastLayers,
                                    QueryTriggerInteraction.Ignore))
                {
                    #region 判断是不是斜坡
                    // 如果射线命中的法线与世界上方向（Vector3.up）之间的夹角                ，大于controller.slopeLimit，则认为是不可以上得斜坡
                    //                                                       大于斜坡角度阈值，小于controller.slopeLimit，则认为是可以上得斜坡
                    //                                                       小于斜坡角度阈值，                           则认为是不在斜坡上(只是在一个比较抖得地面)
                    //                                                       
                    return Vector3.Angle(hit.normal, Vector3.up) > m_slopingGroundAngle;
                    #endregion
                }
                #endregion

                #region 无物体命中
                else
                {
                    #region 如果射线检测没有命中地面，认为是在斜坡上（当在悬崖边的时候，就是没有命中）（这里并没有用球形或胶囊体来检测碰撞）
                    return true;
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #region 不是
            else
            {
                return false;
            }
            #endregion

            #endregion
        }
        #endregion

        #region 根据斜坡角度调整速度（模拟上坡减速、下坡加速）
        /// <summary>
        /// 
        /// </summary>
        /// <param name="upwardForce">上坡力，上坡力比下坡力最好小一点，这样子既可以做到模拟上坡减速，又可以做到上坡不会太吃力而上不去</param>
            /// <param name="downwardForce">下坡力</param>
        public virtual void SlopeFactor(float upwardForce, float downwardForce)
        {
            #region 第一步：判断是不是地面且是斜坡
            // 必须接触地面，且当前地面是斜坡，才进行处理

            #region 不是
            if (!isGrounded || !OnSlopingGround())
            {
                return;
            }
            #endregion

            #region 是
            else
            {
                #region 点积Vector3.Dot
                //点积：“向量a” 在“向量b”方向上的投影，与“向量b的模长”的积（点积是两个向量的长度与它们夹角余弦的积）
                //所以结果就是：标量
                //所以结果   ＞0 则方向基本相同，夹角在0°到90°之间
                //           ＝0 则正交，相互垂直
                //           ＜0 则方向基本相反，夹角在90°到180°之间
                #endregion

                #region 叉积
                //叉乘：如果以“向量a”和 “向量b”构成一个平行四边形，那么这两个向量外积的模长与这个平行四边形的面积相等。
                //所以结果就是：矢量

                #endregion

                //调整量 = 坡度因子 × 力 × 时间增量

                #region 第二步：获取斜坡的坡度（坡度因子）
                //factor 表示斜坡倾斜程度（法线越接近 Vector3.up，factor 越接近 1）
                var factor = Vector3.Dot(Vector3.up, groundNormal);
                #endregion

                #region 第三步：检查当前水平速度是否沿着斜坡向下（力）
                var downwards = Vector3.Dot(localSlopeDirection, lateralVelocity) > 0;

                // 根据方向选择上坡力或下坡力
                var multiplier = downwards ? downwardForce : upwardForce;
                #endregion

                #region 第四步：时间增量Time.deltaTime（时间增量）

                #endregion

                #region 第五步：计算本帧速度调整量（调整量）
                var delta = factor * multiplier * Time.deltaTime;
                #endregion

                #region 第五步：在 localSlopeDirection 方向上增加或减少速度
                lateralVelocity += localSlopeDirection * delta;
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 处理坡度限制（空实现，子类重写）
        protected virtual void HandleSlopeLimit(RaycastHit hit) { }
        #endregion

        #endregion

        #region 悬崖边
        /// <summary>
        /// 处理高地（空实现，子类重写）
        /// </summary>
        /// <param name="hit"></param>
        protected virtual void HandleHighLedge(RaycastHit hit) { }
        #endregion

        #endregion

        #region 受到伤害（空实现，子类重写）
        public virtual void ApplyDamage(int damage, Vector3 origin) { }
        #endregion

        #endregion
    }

















































    // 泛型版本实体类，T继承自Entity<T>
    public abstract class Entity<T> : EntityBase where T : Entity<T>
	{
        #region 成员变量

        #region 引用实体状态管理器
        public EntityStateManager<T> states { get; protected set; }    // 状态管理器
        #endregion

        #endregion

        #region 生命周期函数

        #region Awake
        protected virtual void Awake()
		{
			InitializeController();
			InitializePenetratorCollider();
			InitializeStateManager();
        }
        #endregion

        #region Update

        protected virtual void Update()
		{
            if (controller.enabled || m_collider != null)
            {
                //实体当前状态的onStep()
                HandleStates();
                //角色控制器，控制当前实体的移动（无论是用角色控制器移动、还是其他方法移动）
				HandleController();

                //地形处理：
                //是否在轨道
				HandleSpline();
                //是否在地面
				HandleGround();
                //处理碰撞到的物体
				HandleContacts();
                //调用字类实现的OnUpdate
				OnUpdate();
			}
		}

        protected virtual void OnUpdate() { }
        #endregion

        #region LateUpdate
        //收尾工作、位置/相机最终修正,放LateUpdate里合适
        protected virtual void LateUpdate()
		{
			if (controller.enabled)
			{
				HandlePosition();
				HandlePenetration();
			}
		}
        #endregion

        #endregion

        #region 成员方法

        #region 状态机

        #region 初始化状态管理器
        protected virtual void InitializeStateManager() => states = GetComponent<EntityStateManager<T>>();
        #endregion

        #region 处理状态机的步进逻辑，
        protected virtual void HandleStates() => states.Step();
        #endregion

        #endregion

        #region 碰撞检测

        #region 检测与其他物体的接触（碰撞触发）---------------------------------------------（物体会产生碰撞，就会接触到其他物体）
        protected virtual void HandleContacts()
		{
			#region 第一步：检测与其他实体的重叠，并把结果存入 m_contactBuffer
			var overlaps = OverlapEntity(m_contactBuffer, skinOffset);
			#endregion

			#region 第二步：遍历所有重叠碰撞体
			for (int i = 0; i < overlaps; i++)
		    {
                #region 第三步：排除触发器碰撞体和自身碰撞体
                if (!m_contactBuffer[i].isTrigger && m_contactBuffer[i].transform != transform)
		        {
                    #region 第四步：调用本对象的接触回调
                    OnContact(m_contactBuffer[i]);
                    #endregion

                    #region 第五步：依次调用对方的接触回调（实现双向交互）

                    #region 1、获取该物体上所有实现 IEntityContact 接口的组件
                    var listeners = m_contactBuffer[i].GetComponents<IEntityContact>();
                    #endregion

                    #region 2、依次调用对方的接触回调
                    foreach (var contact in listeners)
		            {
		                contact.OnEntityContact((T)this);
		            }
                    #endregion

                    #endregion

                    #region 第六步：如果接触物体的底部高于角色的顶部（即碰到头顶的物体）
                    if (m_contactBuffer[i].bounds.min.y > controller.bounds.max.y)
		            {
		                // 限制向上的垂直速度（防止继续向上穿透）
		                verticalVelocity = Vector3.Min(verticalVelocity, Vector3.zero);
		            }
                    #endregion
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #region 处理接触事件
        protected virtual void OnContact(Collider other)
        {
            if (other)
            {
                states.OnContact(other);
            }
        }
        #endregion

        #endregion

        #endregion


    }
}
