using UnityEngine;
using UnityEngine.UI;

namespace PLAYERTWO.PlatformerProject
{
    /*
     关卡选项卡
     */

    /// <summary>
    /// UI 关卡卡片组件，用于显示关卡信息并控制关卡选择按钮
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/UI/UI Level Card")] // 编辑器菜单路径
    public class UILevelCard : MonoBehaviour
    {
        #region 成员变量

        #region 内部锁定状态
        //是否该关卡是锁定的
        protected bool m_locked;

        /// <summary>
        /// 是否锁定该关卡
        /// 设置时会同时控制 play 按钮是否可交互
        /// </summary>
        public bool locked
        {
            get { return m_locked; }
            set
            {
                m_locked = value;
                play.interactable = !m_locked; // 如果锁定则按钮不可点击
            }
        }
        #endregion

        #region 该关卡关联的场景名
        public string scene { get; set; }
        #endregion

        #region ui
        [Header("UI 元素")]
        public Text title;           // 关卡标题文本
        public Text description;     // 关卡描述文本
        public Text coins;           // 关卡收集金币数量文本
        public Text time;            // 关卡完成时间文本
        public Image image;          // 关卡图片
        public Button play;          // 开始关卡按钮
        public Image[] starsImages;  // 星星图标数组
        #endregion

        #endregion

        #region 成员方法
        /// <summary>
        /// 使用关卡数据填充 UI 卡片
        /// </summary>
        /// <param name="level">关卡数据对象</param>
        public virtual void Fill(GameLevel level)
        {
            if (level != null)
            {
                #region 设置内部锁定状态
                locked = level.locked;
                #endregion

                #region 设置该关卡关联的场景名
                scene = level.scene;
                #endregion

                #region 更新 UI 文本和图片

                #region text
                title.text = level.name;
                description.text = level.description;
                time.text = GameLevel.FormattedTime(level.time);
                coins.text = level.coins.ToString("000");
                #endregion

                #region image

                #region 关卡图片
                image.sprite = level.image;
                #endregion

                #region 星星图标
                // 根据关卡星星数据显示或隐藏星星图标
                for (int i = 0; i < starsImages.Length; i++)
                {
                    starsImages[i].enabled = level.stars[i];
                }
                #endregion

                #endregion

                #region Button
                if (locked == true)
                {
                    play.interactable = false;
                }
                else
                {
                    play.interactable = true;
                }
                #endregion

                #endregion
            }
        }
        #endregion

        #region 生命周期函数

        #region start 及其初始化函数

        #region start
        /// <summary>
        /// 初始化
        /// 给 play 按钮绑定点击事件
        /// </summary>
        protected virtual void Start()
        {
            play.onClick.AddListener(Play);
        }
        #endregion

        #region 调用游戏加载器加载指定场景
        /// <summary>
        /// 点击 Play 按钮时调用，加载关卡场景
        /// </summary>
        public virtual void Play()
        {
            GameLoader.instance.Load(scene); // 调用游戏加载器加载指定场景
        }
        #endregion

        #endregion

        #endregion
    }
}
