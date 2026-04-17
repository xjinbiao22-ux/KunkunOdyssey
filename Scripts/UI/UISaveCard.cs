using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PLAYERTWO.PlatformerProject
{
    /*
     存档选项卡
     */

    /// <summary>
    /// UI 存档卡片组件，用于显示和操作单个存档槽的数据
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/UI/UI Save Card")] // 编辑器菜单路径
    public class UISaveCard : MonoBehaviour
    {
        #region 成员变量/属性

        /*
         ①该 UISaveCard 依附的是那个 slot存档槽 的索引     m_index
         ②该 slot 存储的 存档信息GameData                  m_data
         ③该slot是否有数据                                 isFilled
         ④空白slot  显示的gameObject                       emptyContainer
           不空白slot显示的gameObject                       dataContainer
         ⑤UI控件和格式
         ⑥选择完存档，下一个场景应该去“关卡选项场景”的场景名
         */

        /// <summary>
        /// ①该 UISaveCard 依附的是那个 slot存档槽 的索引
        /// </summary>
        protected int m_index;
        /// <summary>
        /// ②该 slot 存储的 存档信息GameData 
        /// </summary>
        protected GameData m_data;   // ②当前存档数据
        /// <summary>
        /// ③该slot是否有数据 
        /// </summary>
        public bool isFilled { get; protected set; }

        [Header("容器对象")]
        /// <summary>
        /// ④空白slot  显示的gameObject
        /// </summary>
        public GameObject dataContainer;  // 该slot有存档的时候，  显示的数据 UI 容器
        /// <summary>
        /// ④不空白slot显示的gameObject 
        /// </summary>
        public GameObject emptyContainer; // 该slot没有存档的时候，显示的 UI 容器

        #region ⑤UI相关

        #region button
        [Header("UI 元素")]
        public Button loadButton;  // 加载按钮
        public Button deleteButton;// 删除按钮
        public Button newGameButton; // 新建存档按钮
        #endregion

        #region text
        [Header("文本格式")]
        public string retriesFormat = "00";         // 重试次数文本格式
        public string starsFormat = "00";           // 星星数量文本格式
        public string coinsFormat = "000";          // 金币数量文本格式
        public string dateFormat = "MM/dd/y hh:mm"; // 日期文本格式

        public Text retries;       // 重试次数显示
        public Text stars;         // 星星数量显示
        public Text coins;         // 金币数量显示
        public Text createdAt;     // 存档创建时间显示
        public Text updatedAt;     // 存档最后更新时间显示
        #endregion

        #endregion

        [Header("下一关卡场景")]
        /// <summary>
        /// ⑥选择完存档，下一个场景应该去“关卡选项场景”的场景名
        /// </summary>
        public string nextScene; // 加载存档后要进入的场景名称

        #endregion

        #region 成员方法
        /// <summary>
        /// 根据存档数据填充 UI（创建的时候，删除的时候，初始化的时候）
        /// </summary>
        /// <param name="index">存档槽索引</param>
        /// <param name="data">存档数据，若为 null 则表示该槽为空</param>
        public virtual void Fill(int index, GameData data)
        {
            #region ①
            m_index = index;
            #endregion

            #region ②
            m_data = data;
            #endregion

            #region ③
            isFilled = (data != null);
            #endregion

            #region ④控制容器显示
            dataContainer.SetActive(isFilled);
            emptyContainer.SetActive(!isFilled);
            #endregion

            #region ⑤UI控件

            #region button
            loadButton.interactable = isFilled;
            deleteButton.interactable = isFilled;
            newGameButton.interactable = !isFilled;
            #endregion

            #region text
            if (m_data != null)
            {
                retries.text = data.retries.ToString(retriesFormat);             // 显示重试次数
                stars.text = data.TotalStars().ToString(starsFormat);            // 显示总星星数
                coins.text = data.TotalCoins().ToString(coinsFormat);            // 显示总金币数
                createdAt.text = DateTime.Parse(data.createdAt).ToLocalTime().ToString(dateFormat); // 创建时间
                updatedAt.text = DateTime.Parse(data.updatedAt).ToLocalTime().ToString(dateFormat); // 更新时间
            }
            #endregion

            #endregion
        }
        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// 初始化事件绑定
        /// </summary>
        protected virtual void Start()
        {
            #region button 添加监听
            loadButton.onClick.AddListener(Load);           // 绑定加载事件
            deleteButton.onClick.AddListener(Delete);       // 绑定删除事件
            newGameButton.onClick.AddListener(Create);      // 绑定新建事件
            #endregion
        }

        #region 加载Button
        /// <summary>
        /// 加载当前存档
        /// </summary>
        public virtual void Load()
        {
            #region 第一步：加载存档数据到游戏
            Game.instance.LoadState(m_index, m_data);
            #endregion

            #region 第二步：加载下一场景
            GameLoader.instance.Load(nextScene);
            #endregion
        }
        #endregion

        #region 删除Button
        /// <summary>
        /// 删除当前存档
        /// </summary>
        public virtual void Delete()
        {
            #region 第一步：删除存档
            GameSaver.instance.Delete(m_index);
            #endregion

            #region 第二步：更新 UI 显示为空存档
            Fill(m_index, null);
            #endregion

            #region 第三步：将焦点设置到新建按钮（设置“新建按钮”为高亮）
            /*
             Unity UGUI 中手动设置按钮默认选中的核心代码，作用是：让程序自动选中并高亮指定的 UI 按钮
             EventSystem.current.SetSelectedGameObject(newGameButton.gameObject);
             -----------
             Unity UI 的事件系统
             -------------------
             代表当前场景中唯一激活的 EventSystem 实例
                                 ----------------------
                                代码设置「当前被选中的 UI 对象」为高亮
             */
            EventSystem.current.SetSelectedGameObject(newGameButton.gameObject);
            #endregion
        }
        #endregion

        #region 新建Button
        /// <summary>
        /// 创建一个新存档
        /// </summary>
        public virtual void Create()
        {
            #region 第一步：创建新存档数据
            var data = GameData.Create();
            #endregion

            #region 第二步：保存到对应槽位
            GameSaver.instance.Save(data, m_index);
            #endregion

            #region 第三步：更新 UI 显示存档信息
            Fill(m_index, data);
            #endregion

            #region 第四点：将焦点设置到加载按钮
            EventSystem.current.SetSelectedGameObject(loadButton.gameObject);
            #endregion
        }
        #endregion

        #endregion

        #endregion
    }
}
