using System.Collections;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
当此时是 LedgeHangingPlayerState 悬崖边悬挂的状态：

            先是输入W键，InputSystem 检测到了W的输入，然后将输入的Vector2转化为Vector3
                                        ↓
            因为此时在LedgeHangingPlayerState状态下，
            所以在LedgeHangingPlayerState的OnStep中：通过“inputDirection.z > 0 ”的检测，得知了玩家输入了W键
            
            然后LedgeHangingPlayerState调用player.states.Change<LedgeClimbingPlayerState>();改变现在的状态
                                        ↓
            进入EntityStateManager的Change方法
                                              ①current当前状态退出：                current.Exit(entity); 
                                              ②invoke 关心当前状态退出的逻辑：      events.onExit.Invoke(current.GetType())
                                              ③“last：LedgeHangingPlayerState 14”--> "current：LedgeClimbingPlayerState 15"：
                                                                                                                                保存旧状态 last = current(旧的状态)
                                                                                                                                存入新状态 current = to;
                                              ④新的状态的Enter：                    current.Enter(entity);
                                              ⑤invoke关心进入新的状态的逻辑onEnter：events.onEnter.Invoke(current.GetType());
                                              ⑤关心状态变化的逻辑onChange：         events.onChange?.Invoke();
                                        ↓
             因为 PlayerAnimator 关心 每次状态转化 m_player.states.events.onChange.AddListener(HandleForcedTransitions);
                                 被换掉的状态，是否是注册的“强制转化事件”（这里HandleForcedTransitions只注册了关心LedgeClimbingPlayerState）
             events.onChange?.Invoke();之后就会调用HandleForcedTransitions
                                        ↓
             然后就会触发HandleAnimatorParameters()的OnExit，就会触发player.states.Change（last：LedgeClimbingPlayerState 15 --> current：IdlePlayerState 0）
                                        ↓
             因为在爬上去，爬完的时候，就会切换状态（last：LedgeClimbingPlayerState 15 --> current：IdlePlayerState 0）所以会触发HandleForcedTransitions中的animator.Play
     */

    /// <summary>
    /// 玩家抓悬挂并爬升状态
    /// - 当玩家抓住悬挂物时进入该状态
    /// - 通过协程控制角色从悬挂位置平滑爬到顶端
    /// - 爬升完成后自动切换到 Idle 状态
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Ledge Climbing Player State")]
    public class LedgeClimbingPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入抓悬挂状态
        /// - 启动爬升协程
        /// </summary>
        protected override void OnEnter(Player player)
        {
            m_routine = SetPositionRoutine(player);  // 创建协程
            player.StartCoroutine(m_routine);        // 启动协程
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开抓悬挂状态
        /// - 重置皮肤父对象
        /// - 停止爬升协程
        /// </summary>
        protected override void OnExit(Player player)
        {
            player.ResetSkinParent();       // 重置皮肤父对象
            player.StopCoroutine(m_routine); // 停止协程
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新抓悬挂状态逻辑
        /// - 爬升通过协程完成，这里无需额外逻辑
        /// </summary>
        protected override void OnStep(Player player) { }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理逻辑
        /// - 抓悬挂状态通常不需要处理碰撞
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion
        
        // 协程引用，用于控制爬升动画
        protected IEnumerator m_routine;

        /// <summary>
        /// 控制玩家爬升的协程
        /// - 分两段移动：
        ///   1. 垂直上升到悬挂顶端
        ///   2. 水平移动到顶端安全位置
        /// </summary>
        protected virtual IEnumerator SetPositionRoutine(Player player)
        {
            /*
             该协程有两段Lerp：
             第一部分：垂直匀速移动
             第二部分：水平匀速移动
             */

            #region 第一步：准备工作
            /* 
             因为要用到lerp：
             所以:起始位置
                  终点位置
                  时间
             */

            #region 时间
            var elapsedTime = 0f;
            var totalDuration = player.stats.current.ledgeClimbingDuration;  // 爬升总时长
            var halfDuration = totalDuration / 2f;                           // 分段时间
            #endregion

            var initialPosition = player.transform.localPosition;            // 初始位置

            var targetVerticalPosition = player.transform.position + Vector3.up * (player.height + Physics.defaultContactOffset); // 垂直目标位置
            var targetLateralPosition = targetVerticalPosition + player.transform.forward * player.radius * 2f;                    // 水平目标位置

            #endregion

            #region 第二步：如果玩家有父对象（如挂在移动平台上），转换到父对象局部坐标（这样子，只要改变本地坐标，即可以实现相对坐标的竖直水平的位移，又可以实现跟随移动平台移动）
            if (player.transform.parent != null)
            {
                targetVerticalPosition = player.transform.parent.InverseTransformPoint(targetVerticalPosition);
                targetLateralPosition = player.transform.parent.InverseTransformPoint(targetLateralPosition);
            }

            // 设置皮肤父对象，确保模型位置正确
            player.SetSkinParent(player.transform.parent);
            player.skin.position += player.transform.rotation * player.stats.current.ledgeClimbingSkinOffset;
            #endregion

            #region 第三步：lerp

            #region 第一段：垂直上升
            while (elapsedTime <= halfDuration)
            {
                elapsedTime += Time.deltaTime;
                player.transform.localPosition = Vector3.Lerp(initialPosition, targetVerticalPosition, elapsedTime / halfDuration);
                yield return null;
            }
            player.transform.localPosition = targetVerticalPosition;
            #endregion

            elapsedTime = 0;

            #region 第二段：水平移动到顶端位置
            while (elapsedTime <= halfDuration)
            {
                elapsedTime += Time.deltaTime;
                player.transform.localPosition = Vector3.Lerp(targetVerticalPosition, targetLateralPosition, elapsedTime / halfDuration);
                yield return null;
            }

            // 确保最终位置准确
            player.transform.localPosition = targetLateralPosition;
            #endregion

            #endregion

            #region 第四步：爬升完成，切换到空闲状态
            player.states.Change<IdlePlayerState>();
            #endregion
        }


    }
}
