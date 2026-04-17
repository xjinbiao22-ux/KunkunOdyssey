using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
     和GameController 的作用一样，都是为了解耦：
            Game 是管理游戏的控制器，其主要任务是为了管理存档，
            Level是管理游戏内的小游戏的控制器，当进入了关卡内（就是小游戏内），就由Level管理了
            Level管理关卡内（就是小游戏内）     /// - 结束关卡 / 退出关卡
                                                /// - 暂停与恢复游戏
                                                /// - 玩家重生 / 关卡重启
                                                /// - 增加金币 / 收集星星 / 结算分数-------------------------------------------Level只负责分数的统计，
     */

    /*
     
     LevelController，GameController，ui 是这个游戏的核心
     LevelController，GameController的结构很类似（LevelController成员变量Level(就是player，只不过提炼出来形成了单独一个类)，成员方法LevelScore      LevelPauser     LevelRespawner      LevelFinisher
                                                  GameController 成员变量Game                                             ，成员方法GameSave           GameLoad    ）
     
     所以这也给了我们一些tip：只要该类在“LevelController，GameController，ui”的体系内，就可以引用调用
                                    不在“LevelController，GameController，ui”的体系内，就只能事件监听

     1=====================================================================================
                                                        Level
                                                          ↓
                                          ------------------------------------
                                          |                 |                 |
    LevelScore      LevelPauser     LevelRespawner      LevelFinisher       LevelStart  
        |                |                |                 |
        -----------------------------------------------------
                                ↓
                            LevelController

     2===================================================================================
                                                        
                                            GameSave            GameLoad       Game（管理一个存档（存档内的：life，管理所有关卡存档... ...））
                                                |                   |           |
                                                ---------------------------------
                                                         ↓
                                                    GameController                                              
     */

    /*
     
    做这个游戏的步骤：
        1、最早应该是写player的InputSystem
                               状态机管理类（ update驱动状态机
                                              状态机切换
                                              人物移动算法，初步实现移动
                                              增加人物动画
                                              增加制动状态和旋转）
        2、Level部分
        3、UI部分
        4、game部分
        5、
                               
     
     */

    /// <summary>
    /// 关卡控制器
    /// 该类负责统一管理关卡内的常用操作，例如：
    /// - 结束关卡 / 退出关卡
    /// - 暂停与恢复游戏
    /// - 玩家重生 / 关卡重启
    /// - 增加金币 / 收集星星 / 结算分数
    /// 它通过访问关卡功能类的单例（LevelFinisher、LevelRespawner、LevelScore、LevelPauser）
    /// 来完成对应的操作，方便在其他地方统一调用，而不必直接操作这些类。
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Level/Level Controller")]
	public class LevelController : MonoBehaviour
	{
        /*
         Pause
         Respawn
         Restart
         Exit
         */

        #region 处理器

        /*
         关卡管理的事情：
                        结束
                        暂停
                        重生
                        计分
                        
         */

        #region 关卡结束处理器
        /// <summary>
        /// 关卡结束处理器（单例）
        /// 用于处理通关、退出关卡等操作
        /// </summary>
        protected LevelFinisher m_finisher => LevelFinisher.instance;
        #endregion

        #region 关卡暂停控制器
        /// <summary>
        /// 关卡暂停控制器（单例）
        /// 用于控制游戏暂停和恢复
        /// </summary>
        protected LevelPauser m_pauser => LevelPauser.instance;
        #endregion

        #region 关卡重生处理器
        /// <summary>
        /// 关卡重生处理器（单例）
        /// 用于处理玩家复活、重新开始关卡等操作
        /// </summary>
        protected LevelRespawner m_respawner => LevelRespawner.instance;
        #endregion

        #region 关卡计分系统
        /// <summary>
        /// 关卡计分系统（单例）
        /// 用于管理金币、星星收集和分数结算
        /// </summary>
        protected LevelScore m_score => LevelScore.instance;
        #endregion

        #endregion

        #region 成员方法

        #region ================= 关卡结束相关 =================

        #region 完成关卡
        /// <summary>
        /// 完成关卡（调用 LevelFinisher.Finish）
        /// </summary>
        public virtual void Finish() => m_finisher.Finish();
        #endregion

        #region 退出关卡
        /// <summary>
        /// 退出关卡（调用 LevelFinisher.Exit）
        /// </summary>
        public virtual void Exit() => m_finisher.Exit();
        #endregion

        #endregion

        #region ================= 暂停与恢复 =================

        /// <summary>
        /// 暂停或恢复游戏
        /// </summary>
        /// <param name="value">true 为暂停，false 为恢复</param>
        public virtual void Pause(bool value) => m_pauser.Pause(value);

        #endregion

        #region ================= 重生与重启 =================

        #region 让玩家复活-------------------------

        /*
         玩家复活流程：如果是玩家点击Restart Checkpoint Button，就会根据在 LevelController类中给Restart Checkpoint Button的on Click绑定的事件Respawn(bool consumeRetries)调用它（传入的是false，代表不是死亡后重试）
                                   ↓
         m_respawner.Respawn
                                   ↓
         开启协程Routine(consumeRetries)（判断是否可以复活的协程），Routine(consumeRetries)判断出可以调复活协程
                                   ↓
         RespawnRoutine(consumeRetries)（复活协程）：根据consumeRetries得出是主动重试，不是死亡重试，就不用扣命
                                   ↓
         
         */

        /*
         死亡复活流程：
                    调用了player的ApplyDamage，就会判断是否是死亡
                                    ↓
                    看看是否有关心player死亡，注册了监听函数的：playerEvents.OnDie?.Invoke();
                                    ↓
                    LevelRespawner关心： m_level.player.playerEvents.OnDie.AddListener(() => Respawn(true));
                                    ↓
                    调用LevelRespawner的Respawn
                                    ↓

         */

        /// <summary>
        /// 让玩家复活
        /// </summary>
        /// <param name="consumeRetries">是否消耗剩余重试次数</param>
        public virtual void Respawn(bool consumeRetries) => m_respawner.Respawn(consumeRetries);
        #endregion

        #region 重新开始关卡
        /// <summary>
        /// 重新开始关卡
        /// </summary>
        public virtual void Restart() => m_respawner.Restart();
        #endregion

        #endregion

        #region ================= 计分系统 =================

        /*
         
        整个流程：
                第一步：给coin、Bouncy Coin、
                          blue coin、Hidden Coin
                          red coin、
                          life、Bouncy life
                          heart、Bouncy Heart Variant
                          挂载上Collectable脚本
                                    ↓
                第二步：给coin、Bouncy Coin、
                          blue coin、Hidden Coin、
                          red coin、挂载上该LevelController脚本

                        给life、Bouncy life
                          heart、Bouncy Heart Variant挂载上GameController脚本
                                    ↓
                第三步：给coin、Bouncy Coin、
                          blue coin、Hidden Coin、
                          red coin、的Collectable    脚本的OnCollect事件（拖入自己）

                        给life、Bouncy life
                          heart、Bouncy Heart Variant脚本的OnCollect事件（拖入自己）

                第四步：当coin、Bouncy Coin、
                          blue coin、Hidden Coin、
                          red coin、
                          被player触碰到
                          OnTriggerStay就会激活------------（接下来的过程去Collectable中查看）

                然后Collectable 就会触发 onCollect 
                因为 Collectable的onCollect事件变量 在inspector窗口中 就被拖入了一起被挂载的LevelController脚本（Collectable和LevelController/GameControllery一定是一起被挂载的）
                所以计分就完成了
         */

        /// <summary>
        /// 增加金币数量
        /// </summary>
        /// <param name="amount">增加的金币数量</param>
        public virtual void AddCoins(int amount) => m_score.coins += amount;

        #endregion

        #endregion
    }
}
