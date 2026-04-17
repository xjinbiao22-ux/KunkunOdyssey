using System.Collections.Generic;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家状态管理器 (Player State Manager)。
    /// 负责管理玩家可用的状态（如移动、跳跃、攻击、旋转等），
    /// 并通过 EntityStateManager 基类实现状态机的统一管理。
    /// 
    /// 注意：
    /// - 必须挂载在 Player 对象上，因为它需要管理 Player 的状态。
    /// - 内部通过 states 数组存储状态类名，并在运行时转换为实际的状态对象。
    /// </summary>
    [RequireComponent(typeof(Player))]// 该特性作用：强制要求该组件所在的物体必须挂有 Player 组件
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player State Manager")] // Unity 编辑器菜单入口 它会在Unity编辑器的上方栏的 Component 选项里 添加“PLAYER TWO/Platformer Project/Player/Player State Manager”选项
                                                                                    // 然后你就可以选择场景上的一个gameObject，然后选择Unity编辑器的上方的 Component 栏 然后“PLAYER TWO/Platformer Project/Player/Player State Manager”，给这个gameObject添加Player State Manager脚本
    public class PlayerStateManager : EntityStateManager<Player>
    {
        #region 存 “玩家所有状态的名称" 的字符串数组 
        /// <summary>
        /// 玩家状态类的字符串数组。
        /// 示例：
        /// states = { "IdlePlayerState", "RunPlayerState", "JumpPlayerState", "SpinPlayerState" }
        /// </summary>
        [ClassTypeName(typeof(PlayerState))]// 该特性作用：使用 ClassTypeName 特性，让 该变量 可以在 Unity Inspector 面板中以下拉菜单的形式出现，从而挂载该脚本的gameObject，可以通过下拉菜单 选择状态 。
        public string[] states;
        #endregion

        #region 初始化“玩家的所有状态类”的列表。
        /// <summary>
        /// 重写基类方法，获取该玩家的状态列表。
        /// 会将 states 中的字符串类名数组转换为真正的状态对象列表。
        /// </summary>
        /// <returns>返回一个包含所有状态的 List<EntityState<Player>>。</returns>
        protected override List<EntityState<Player>> GetStateList()
        {
            // 调用 PlayerState 的辅助方法，把字符串数组转换为状态对象集合
            // 例如： "RunPlayerState" → new RunPlayerState()
            return CreateListFromStringArray<Player>(states);
        }
        #endregion
    }
}