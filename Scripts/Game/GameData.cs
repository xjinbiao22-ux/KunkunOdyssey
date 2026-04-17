using System;
using System.Linq;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
       存档的数据结构类
    */

	/// <summary>
	/// 游戏数据类，用于保存游戏存档信息，包括重试次数、关卡数据和存档时间。
	/// 该类可序列化，方便存取和网络传输。
	/// </summary>
	[Serializable]
	public class GameData
	{
        #region 成员变量

        #region 存档

        #region 存档创建时间
        /// <summary>
        /// 存档创建时间，字符串格式。
        /// </summary>
        public string createdAt;
        #endregion

        #region 存档最后更新时间
        /// <summary>
        /// 存档最后更新时间，字符串格式。
        /// </summary>
        public string updatedAt;
        #endregion

        #endregion

        #region life
        /// <summary>
        /// 当前游戏剩余的重试次数。
        /// </summary>
        public int retries;
        #endregion

        #region 存档内所有关卡的存档数据数组。
        /// <summary>
        /// 所有关卡的存档数据数组。
        /// </summary>
        public LevelData[] levels;
        #endregion

        #endregion

        #region 成员方法

        #region 存档（创建存档
        /// <summary>
        /// 运行时创建一个新的默认游戏数据实例，初始重试次数和关卡锁定状态来自当前游戏实例。
        /// </summary>
        /// <returns>新的游戏存档数据对象。</returns>
        public static GameData Create()
		{
			return new GameData()
			                    {
                                    #region 初始化life
                                    // 初始重试次数使用当前游戏实例的默认值
                                    retries = Game.instance.initialRetries,
                                    #endregion

                                    #region 初始化所有关卡的数据

                                    // 生成所有关卡的默认存档数据（锁定状态）
                                    #region 1、从Game实例引用中，获得关卡配置数组（所有关卡的配置都是在Game所挂载的对象的inspector窗口配置的），用select把一个一个关卡配置拿出来初始化
                                    levels = Game.instance.gamelevels.Select(
                                                                           #region 2、根据select拿出来的每一个关卡配置，初始化 Level
                                                                           (level) =>
				                                                                    {
                                                                                        return new LevelData()
					                                                                                        {
						                                                                                        locked = level.locked
					                                                                                        };
                                                                                    }
                                                                           #endregion
                                                                        ).ToArray(),
                                    #endregion
                                    #endregion

                                    // 创建和更新时间均设为当前UTC时间字符串
                                    #region 创建时间
                                    createdAt = DateTime.UtcNow.ToString(),
                                    #endregion

                                    #region 更新日期
                                    updatedAt = DateTime.UtcNow.ToString()
                                    #endregion
                                };      
        }
        #endregion

        //life的是由Game类管理

        #region 存档内所有关卡的存档数据中有（星星，金币）

        #region 星星
        /// <summary>
        /// 计算并返回所有关卡中已收集的星星总数。
        /// </summary>
        /// <returns>星星总数。</returns>
        public virtual int TotalStars()
		{
            #region  通过 Aggregate 方法累加所有关卡的CollectedStars()返回值
            /*
            Aggregate（LINQ 聚合函数）：把一堆数据合并成一个结果
            参数1：初始值，这里是0 代表 星星从 0 开始累加
            参数2：要求是一个 方法（委托），这里是匿名函数                     
             */
            /*
             原理：    初始值   +   acc 
                    ＝ 初始值   +  （ 匿名函数(从levels中取出的一个) + 匿名函数(从levels中取出的一个) 匿名函数(从levels中取出的一个) + ...）
             */

            return levels.Aggregate(
                                    0,
                                    (acc, level) =>
			                                        {
				                                        var total = level.CollectedStars();
				                                        return acc + total;
			                                        }
                                   );
            #endregion
        }
        #endregion

        #region 金币
        /// <summary>
        /// 计算并返回所有关卡中已收集的金币总数。
        /// </summary>
        /// <returns>金币总数。</returns>
        public virtual int TotalCoins()
		{
            #region 通过 Aggregate 方法累加所有关卡的coins字段
            return levels.Aggregate(0, (acc, level) => acc + level.coins);
            #endregion
        }
        #endregion

        #endregion

        #region GameData转json
        /// <summary>
        /// 将当前 GameData 对象序列化为 JSON 字符串。
        /// </summary>
        /// <returns>JSON 格式字符串。</returns>
        public virtual string ToJson()
		{
			return JsonUtility.ToJson(this);
		}
        #endregion

        #region json转GameData
        /// <summary>
        /// 从 JSON 字符串反序列化得到 GameData 对象。
        /// </summary>
        /// <param name="json">包含游戏数据的 JSON 字符串。</param>
        /// <returns>反序列化后的 GameData 对象。</returns>
        public static GameData FromJson(string json)
		{
			return JsonUtility.FromJson<GameData>(json);
		}
        #endregion

        #endregion
    }
}
