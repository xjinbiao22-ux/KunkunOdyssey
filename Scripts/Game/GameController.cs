using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
     为什么要有GameController类，
     因为 为了 解耦：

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

            1，2 和 ui 是这个游戏框架的核心

            所以这也给了我们一些tip：只要该类在“1，2 和 ui”的体系内，就可以引用调用
                                           不在“1，2 和 ui”的体系内，就只能事件监听

            而2体系中，Game      的retries，关心体系之外的 “life奖励”
                       GameLoader的Load   ，关心体系之外的 “player的life耗尽、player到达通关点通关”

            所以为了解耦，我们就把这两个单独领出来，放入GameController类中，写入关心的逻辑触发时，应该调用的方法

            同理LevelController也是
     */


    [AddComponentMenu("PLAYER TWO/Platformer Project/Game/Game Controller")]
	public class GameController : MonoBehaviour
	{
        #region 成员变量
        protected Game m_game => Game.instance;//类名可以直接点出变量，是因为 单例模式里的instance是static变量
		protected GameLoader m_loader => GameLoader.instance;
        #endregion

        #region 成员方法
        public virtual void AddRetries(int amount) => m_game.retries += amount;
		public virtual void LoadScene(string scene)
        {
            m_loader.Load(scene);
        }
        #endregion
    }
}
