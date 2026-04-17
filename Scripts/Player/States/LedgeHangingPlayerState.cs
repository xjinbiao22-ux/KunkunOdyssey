using UnityEngine;
using System.Collections;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家抓悬挂状态
    /// - 当玩家挂在悬崖边缘时进入该状态
    /// - 处理悬挂位置、左右移动、跳跃、释放悬挂、爬升等逻辑
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Ledge Hanging Player State")]
    public class LedgeHangingPlayerState : PlayerState
    {
        #region 成员变量
        // 是否保持父对象（用于爬升时防止重置父对象）
        protected bool m_keepParent;

        // 延迟清理父对象的协程引用
        protected Coroutine m_clearParentRoutine;

        // 清理父对象的延迟时间
        protected const float k_clearParentDelay = 0.25f;
        #endregion

        #region 进入状态阶段
        /// <summary>
        /// 进入抓悬挂状态
        /// - 调整玩家皮肤偏移
        /// - 重置跳跃、空中旋转和空中冲刺次数
        /// </summary>
        protected override void OnEnter(Player player)
        {
            if (m_clearParentRoutine != null)
                player.StopCoroutine(m_clearParentRoutine); // 停止可能存在的清理协程,当玩家输入跳跃，player跳起来又回到了悬挂状态

            m_keepParent = false;
            player.skin.position += player.transform.rotation * player.stats.current.ledgeHangingSkinOffset;
            player.ResetJumps();       // 重置跳跃次数
            player.ResetAirSpins();    // 重置空中旋转次数
            player.ResetAirDash();     // 重置空中冲刺次数
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开抓悬挂状态
        /// - 启动延迟协程清理父对象
        /// - 还原皮肤偏移
        /// </summary>
        protected override void OnExit(Player player)
        {
            m_clearParentRoutine = player.StartCoroutine(ClearParentRoutine(player));
            player.skin.position -= player.transform.rotation * player.stats.current.ledgeHangingSkinOffset;
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新抓悬挂状态逻辑
        /// - 检测悬挂顶端和侧面位置
        /// - 处理玩家左右移动、释放悬挂、跳跃、爬升
        /// - 如果悬挂条件失效，切换到下落状态
        /// </summary>
        protected override void OnStep(Player player)
        {
            /*
             因为如果抓住了，其player附件有移动漂浮平台，就会影响player是否能抓住
             */

            #region 顶端检测参数
            //向前偏移：玩家半径 + 最大向前检测距离
            var ledgeTopMaxDistance = player.radius + player.stats.current.ledgeMaxForwardDistance;
            //向上偏移：玩家身高一半 + 最大向下检测距离
            var ledgeTopHeightOffset = player.height * 0.5f + player.stats.current.ledgeMaxDownwardDistance;
            //player头顶上方 0.25 米 + 身体半径再往前一点的悬空点
            var topOrigin = player.position + Vector3.up * ledgeTopHeightOffset + player.transform.forward * ledgeTopMaxDistance;
            #endregion

            #region 侧面检测参数
            //从玩家胸口高度的位置，作为侧面检测起点。
            var sideOrigin = player.position + Vector3.up * player.height * 0.5f + Vector3.down * player.stats.current.ledgeSideHeightOffset;
            //射线长度
            var rayDistance = player.radius + player.stats.current.ledgeSideMaxDistance;
            //球形射线的半径（用来检测墙面）
            var rayRadius = player.stats.current.ledgeSideCollisionRadius;
            #endregion

            #region 检测是否能维持本状态

            #region 能（前面有墙 + 头顶面前的下面有悬崖平面 → 可以扒墙！）
            //侧面检测（球形射线检测：胸的前面有没有墙面或者平台，并返回击中的点）和顶端检测（射线检测：头顶前面一点的位置往下射，有没有碰到悬崖顶部，并返回击中的悬崖面的点）
            if (Physics.SphereCast(sideOrigin, 
                                   rayRadius, 
                                   player.transform.forward, 
                                   out var sideHit,
                                   rayDistance, 
                                   player.stats.current.ledgeHangingLayers, 
                                   QueryTriggerInteraction.Ignore) 
                && Physics.Raycast(topOrigin, 
                                   Vector3.down, 
                                   out var topHit, 
                                   player.height,
                                   player.stats.current.ledgeHangingLayers, 
                                   QueryTriggerInteraction.Ignore))
            {
                #region 本状态

                #region 移动
                var inputDirection = player.inputs.GetMovementDirection();
                #endregion

                #region 左右移动时，位置计算

                #region 左右移动时的水平位置（x, 0, z）
                /*
                    ledgeSideOrigin = sideOrigin + player.transform.right * Mathf.Sign(inputDirection.x) * player.radius;
                                      -----------
                                      之前球形射线检测返回击中的点
                                                   ----------------------
                                                   player的transform.right  
                                                                            ----------------------------
                                                                            只会返回 -1，0，1
                                                                                                           ------------------
                                                                                                           player的碰撞器半径
                    ----------------
                之前球形射线检测返回击中的点，的左右半个身位的位置
                 */
                var ledgeSideOrigin = sideOrigin + player.transform.right * Mathf.Sign(inputDirection.x) * player.radius;
                #endregion

                #region 左右移动时的player的y的数值
                /*
                    因为player的y就是比悬崖面低半个height：
                 */
                var ledgeHeight = topHit.point.y - player.height * 0.5f;
                #endregion

                #endregion

                #region 爬上悬崖时，位置计算

                #region 爬上悬崖时垂直偏移（相对于悬崖面的击中点）
                /*
                 为什么要加上Physics.defaultContactOffset，因为player爬上了悬崖，与地面就有接触了
                 */
                var destinationHeight = Vector3.up * (player.height * 0.5f + Physics.defaultContactOffset);
                #endregion

                #region 爬上悬崖时前后偏移（相对于悬崖面的击中点）
                var destinationLateral = player.transform.forward * player.radius;
                #endregion

                #region 爬上的点
                var climbDestination = topHit.point + destinationHeight + destinationLateral;
                #endregion

                #endregion

                #region 始终面向悬崖璧

                #region 悬崖璧的法线的单位向量（法线垂直指向悬崖璧）
                /*
                 sideHit.normal是悬崖璧的法线
                 */
                var sideForward = -new Vector3(sideHit.normal.x, 0, sideHit.normal.z).normalized;
                #endregion

                #region 使play始终面向悬崖璧
                // 面向悬挂墙方向
                player.FaceDirection(sideForward);
                #endregion

                #endregion

                #region 检测是否可以左右移动

                #region 可以，计算左右移动的速度
                if (Physics.Raycast(ledgeSideOrigin, 
                                    sideForward, 
                                    rayDistance,
                                    player.stats.current.ledgeHangingLayers, 
                                    QueryTriggerInteraction.Ignore))
                {
                    player.lateralVelocity = player.transform.right * inputDirection.x * player.stats.current.ledgeMovementSpeed;
                }
                #endregion

                #region 不可以
                else
                {
                    player.lateralVelocity = Vector3.zero;
                }
                #endregion

                #endregion

                #region 固定玩家悬挂位置
                /*
                所有Entity，在update中，是先HandleStates();
				                          再HandleController();

                所以可以认为是 本帧的固定玩家悬挂位置，在调整上一帧HandleController移动后player的位置

                player.transform.position = new Vector3(sideHit.point.x, ledgeHeight, sideHit.point.z) - sideForward * player.radius - player.center;
                                            ----------------------------------------------------------
                                            因为悬崖璧的击中点是由球形检测得到的，其y的位置就是悬崖面的位置减去自身高度的一半
                                                                                                         ---------------------------
                                                                                                         因为悬挂要紧紧贴住悬崖璧，所以就要碰撞点减去player的Collider半径
                                                                                                                                       -------------
                                                                                                                                       如果碰撞器有偏移就要减去player.center

                 */
                player.transform.position = new Vector3(sideHit.point.x, ledgeHeight, sideHit.point.z) - sideForward * player.radius - player.center;
                #endregion

                #endregion

                #region 其他状态

                // 检测释放悬挂（向下）
                if (player.inputs.GetReleaseLedgeDown())
                {
                    player.FaceDirection(-sideForward);
                    player.states.Change<FallPlayerState>();
                }
                // 检测跳跃
                else if (player.inputs.GetJumpDown())
                {
                    player.Jump(player.stats.current.maxJumpHeight);
                    player.states.Change<FallPlayerState>();
                }
                // 检测爬升
                else if (inputDirection.z > 0 
                         && player.stats.current.canClimbLedges
                         /*
                          碰到的这个悬崖，是否在【允许攀爬的图层】里面，
                          */
                         && ((1 << topHit.collider.gameObject.layer) & player.stats.current.ledgeClimbingLayers) != 0 
                         /*
                          这个攀爬的目标点合适
                          */
                         && player.FitsIntoPosition(climbDestination))
                {
                    //攀爬时父节点要保留（因为需要改变父节点的都是移动平台）
                    m_keepParent = true;
                    player.states.Change<LedgeClimbingPlayerState>();
                    player.playerEvents.OnLedgeClimbing?.Invoke();
                }
                #endregion
            }
            #endregion

            #region 不能
            else
            {
                // 悬挂条件不满足 → 下落
                player.states.Change<FallPlayerState>();
            }
            #endregion

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理逻辑
        /// - 抓悬挂状态通常不处理碰撞
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion
        


        /// <summary>
        /// 延迟清理父对象协程
        /// - 如果爬升保持父对象则跳过清理
        /// </summary>
        protected virtual IEnumerator ClearParentRoutine(Player player)
        {
            /*
             一开始是标记false，
             然后player离开悬挂状态，进入其他状态（不是攀爬状态），就会调用OnExit，然后开启ClearParentRoutine，就会清除父对象
                                     进入攀爬状态，                就会调用OnExit，然后开启ClearParentRoutine，就不会清除父对象
             */

            if (m_keepParent) yield break;

            yield return new WaitForSeconds(k_clearParentDelay);

            player.transform.parent = null;
        }
    }
}
