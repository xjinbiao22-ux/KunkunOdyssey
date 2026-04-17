using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// UI 焦点保持器，确保在使用控制器或键盘导航时，
    /// 总有一个 UI 元素保持选中状态，避免焦点丢失
    /// UI 焦点丢失的 7 种最常见情况：
    ///                                 1、点击了 UI 以外的空白区域（最常见！）
    ///                                 2、按钮被隐藏、被销毁、被禁用时
    ///                                 3、打开 再 关闭 再 打开 当前面板时（面板切换）
    ///                                 4、使用鼠标 / 触摸操作后：只要你用鼠标点任何非按钮的地方，焦点立刻消失。
    ///                                 5、EventSystem 自动丢失焦点（Unity 原生 BUG）：某些动画、位移、布局刷新时，Unity 会莫名其妙清空焦点。这是原生机制问题。
    ///                                 6、输入系统切换（旧 Input / 新 Input System）
    ///                                 7、按住方向键快速切换时
    /// </summary>
    [RequireComponent(typeof(EventSystem))] // 确保挂载此脚本的 GameObject 有 EventSystem 组件
    [AddComponentMenu("PLAYER TWO/Platformer Project/UI/UI Focus Keeper")] // 编辑器菜单路径
    public class UIFocusKeeper : MonoBehaviour
    {
        #region 成员变量
        // 上一次被选中的 UI 对象
        protected GameObject m_lastSelected;

        // EventSystem 引用，用于管理 UI 事件和焦点
        protected EventSystem m_eventSystem;
        #endregion

        #region 生命周期函数

        #region Start
        /// <summary>
        /// 初始化 EventSystem 引用
        /// </summary>
        protected virtual void Start()
        {
            m_eventSystem = GetComponent<EventSystem>();
        }
        #endregion

        #region Update
        /// <summary>
        /// 每帧更新焦点状态，确保总有 UI 元素被选中
        /// </summary>
        protected virtual void Update()
        {
            #region 判断当前没有选中的 UI 对象

            #region 没有
            if (!m_eventSystem.currentSelectedGameObject)
            {
                // 如果上一次选中的对象存在、处于激活状态，并且可交互
                if (m_lastSelected && m_lastSelected.activeSelf && m_lastSelected.GetComponent<Selectable>().interactable)
                {
                    // 将上一次选中的对象重新设置为当前选中对象
                    m_eventSystem.SetSelectedGameObject(m_lastSelected);
                }
            }
            #endregion

            #region 有
            else
            {
                // 当前有选中对象，则更新 m_lastSelected 为当前选中对象
                m_lastSelected = m_eventSystem.currentSelectedGameObject;
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion
    }
}