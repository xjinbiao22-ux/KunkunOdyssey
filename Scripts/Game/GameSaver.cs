using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
	 
	游戏存档管理器
	 
	 */

    /*
     
    初始化存档文件名：存档文件的基础文件名_存档slot.文件拓展名
                      --------------------      
                              ③
                                           --------
                                              ⑤
                                                    ----------
                                                      ①
                                                      ②
                                                      ④

     */

    /// <summary>
    /// 游戏存档管理器（单例模式）。
    /// 负责将游戏数据保存到不同的存储介质（文件或 PlayerPrefs），
    /// 并支持读取、删除和批量获取存档。
    /// 支持三种存档方式：
    /// - Binary（二进制文件存储，体积小，无法直接读取）
    /// - JSON（文本可读，方便调试）
    /// - PlayerPrefs（存储在注册表或本地配置文件中）
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Game/Game Saver")]
	public class GameSaver : Singleton<GameSaver>
	{
        #region 成员变量/属性

        #region ①mode
        /// <summary>
        /// 存档模式。
        /// </summary>
        public enum Mode { Binary, JSON, PlayerPrefs }
        #endregion

        #region ②当前使用的存档模式。
        /// <summary>
        /// 当前使用的存档模式。
        /// </summary>
        public Mode mode = Mode.Binary;
        #endregion

        #region ③存档文件的基础文件名（不包含扩展名和槽位号）。
        /// <summary>
        /// 存档文件的基础文件名（不包含扩展名和槽位号）。
        /// </summary>
        public string fileName = "save";
        #endregion

        #region ④文件拓展名

        #region 二进制文件的扩展名
        /// <summary>
        /// 二进制文件的扩展名（默认为 .data）。
        /// </summary>
        public string binaryFileExtension = "data";
        #endregion

        #region JOSN文件的拓展名
        public string jsonFileExtension = "json";
        #endregion

        #endregion

        #region ⑤存档槽位总数。
        /// <summary>
        /// 存档槽位总数。
        /// 游戏可同时存在的最大存档数。
        /// </summary>
        protected static readonly int TotalSlots = 5;
        #endregion

        #endregion

        #region 成员方法

        #region Save

        #region 存档函数入口
        /// <summary>
        /// 保存游戏数据到指定的存档槽位。
        /// 根据当前 mode 选择保存方式。
        /// </summary>
        /// <param name="data">要保存的游戏数据对象。</param>
        /// <param name="index">存档槽位编号（0~TotalSlots-1）。</param>
        public virtual void Save(GameData data, int index)
		{
			switch (mode)
			{
				default:
				case Mode.Binary:
					SaveBinary(data, index);
					break;
				case Mode.JSON:
					SaveJSON(data, index);
					break;
				case Mode.PlayerPrefs:
					SavePlayerPrefs(data, index);
					break;
			}
		}
        #endregion

        #region 存档方式

        #region Binary 存档方式
        /// <summary>
        /// 以二进制格式保存数据到文件。
        /// 这种方式存储空间小，但不方便直接查看。
        /// </summary>
        protected virtual void SaveBinary(GameData data, int index)
		{
            #region 第一步：初始化存档文件名和路径
            var path = GetFilePath(index);
            #endregion

            print(path);

            #region 第二步：用using包裹的方式，创建文件流 打开 刚刚的路径 
            using (var stream = new FileStream(path, FileMode.Create))
            {
                #region 第三步：创建二进制格式化器
                var formatter = new BinaryFormatter();
                #endregion

                #region 第四步：将数据序列化并写入文件
                formatter.Serialize(stream, data);
                #endregion
            }
            #endregion
        }
        #endregion

        #region JSON 存档方式
        /// <summary>
        /// 以 JSON 格式保存数据到文件。
        /// 这种方式可直接查看和编辑，方便调试。
        /// </summary>
        protected virtual void SaveJSON(GameData data, int index)
		{
            #region 第一步：转化为json
            var json = data.ToJson();
            #endregion

            #region 第二步：初始化存档文件名和路径
            var path = GetFilePath(index);
            #endregion

            #region 第三步：创建并写入 刚刚的存档文件名和路径
            File.WriteAllText(path, json);
            #endregion
        }
        #endregion

        #region PlayerPrefs 存档方式
        /// <summary>
        /// 将数据保存到 PlayerPrefs（JSON 格式字符串）。
        /// </summary>
        protected virtual void SavePlayerPrefs(GameData data, int index)
        {
            #region 第一步：data转化为json（就是为了转化为string）
            var json = data.ToJson();
            #endregion

            #region  第二步：index转化为string
            var key = index.ToString();
            #endregion

            #region 第三步：用playerPrefs保存
            PlayerPrefs.SetString(key, json);
            #endregion
        }

        #region delete
        /// <summary>
        /// 删除 PlayerPrefs 中的存档数据。
        /// </summary>
        protected virtual void DeletePlayerPrefs(int index)
        {
            #region  第一步：index转化为string
            var key = index.ToString();
            #endregion

            #region 第二步：用PlayerPrefs删除
            if (PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #endregion

        #region Load

        #region 读档函数入口

        #region 读取单个
        /// <summary>
        /// 从指定的存档槽位读取游戏数据。
        /// 如果存档不存在，返回 null。
        /// </summary>
        /// <param name="index">存档槽位编号。</param>
        public virtual GameData Load(int index)
		{
			switch (mode)
			{
				default:
				case Mode.Binary:
					return LoadBinary(index);
				case Mode.JSON:
					return LoadJSON(index);
				case Mode.PlayerPrefs:
					return LoadPlayerPrefs(index);
			}
		}
        #endregion

        #region 读取所有存档槽位的游戏数据。
        /// <summary>
        /// 读取所有存档槽位的游戏数据。
        /// 返回一个长度为 TotalSlots 的数组。
        /// </summary>
        public virtual GameData[] LoadList()
		{
			var list = new GameData[TotalSlots];

			for (int i = 0; i < TotalSlots; i++)
			{
				var data = Load(i);

				if (data != null)
				{
					list[i] = data;
				}
			}

			return list;
		}
        #endregion

        #endregion

        #region 读档方式

        #region Binary Load
        /// <summary>
        /// 从二进制文件读取游戏数据。
        /// </summary>
        protected virtual GameData LoadBinary(int index)
        {
            #region 第一步：得到文件路径
            var path = GetFilePath(index);
            #endregion

            #region 第二步：读取文件
            if (File.Exists(path))
            {
                #region 创建二进制格式化器
                var formatter = new BinaryFormatter();
                #endregion

                #region 声明GameData变量
                GameData data;
                #endregion

                #region 用using包裹的方式，创建文件流 打开 刚刚的路径 
                using ( var stream = new FileStream(path, FileMode.Open) )
                {
                    #region 反序列化读取数据
                    data = formatter.Deserialize(stream) as GameData;
                    #endregion
                }
                #endregion

                return data;
            }
            else
            {
                return null;
            }
            #endregion
        }
        #endregion

        #region JSON load
        /// <summary>
        /// 从 JSON 文件读取游戏数据。
        /// </summary>
        protected virtual GameData LoadJSON(int index)
        {
            #region 第一步：得到文件路径
            var path = GetFilePath(index);
            #endregion

            #region 第二步：读取文件
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return GameData.FromJson(json);
            }
            else
            {
                return null;
            }
            #endregion
        }
        #endregion

        #region PlayerPrefs load
        /// <summary>
        /// 从 PlayerPrefs 读取数据。
        /// </summary>
        protected virtual GameData LoadPlayerPrefs(int index)
        {
            #region  第一步：index转化为string
            var key = index.ToString();
            #endregion

            #region 第二步：用playerPrefs读取
            if (PlayerPrefs.HasKey(key))
            {
                var json = PlayerPrefs.GetString(key);
                return GameData.FromJson(json);
            }
            else
            {
                return null;
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 删除

        #region 删除存档
        /// <summary>
        /// 删除指定存档槽位的数据。
        /// </summary>
        /// <param name="index">存档槽位编号。</param>
        public virtual void Delete(int index)
		{
			switch (mode)
			{
				default:
				case Mode.Binary:
				case Mode.JSON:
					DeleteFile(index);
					break;
				case Mode.PlayerPrefs:
					DeletePlayerPrefs(index);
					break;
			}
		}
        #endregion

        #region 文件删除
        /// <summary>
        /// 删除指定槽位的存档文件。
        /// </summary>
        protected virtual void DeleteFile(int index)
		{
			var path = GetFilePath(index);

			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
        #endregion

        #endregion

        #region 文件路径
        /// <summary>
        /// 获取指定存档槽位的文件路径。
        /// 根据当前 mode 自动选择扩展名（.json 或自定义二进制扩展名）。
        /// 存储路径使用 Application.persistentDataPath（持久化目录）。
        /// </summary>
        protected virtual string GetFilePath(int index)
		{
            #region 第一步：文件拓展名（是“json”还是“二进制文件拓展名”）
            var extension = mode == Mode.JSON ? jsonFileExtension : binaryFileExtension;
            #endregion

            #region 第二步：
            return Application.persistentDataPath + $"/{fileName}_{index}.{extension}";
            #endregion
        }
        #endregion

        #endregion
    }
}
