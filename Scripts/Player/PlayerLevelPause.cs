using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	[RequireComponent(typeof(Player))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player Level Pause")]
	public class PlayerLevelPause : MonoBehaviour
	{
		#region 成员变量
		protected Player m_player;
		protected LevelPauser m_pauser;
		#endregion
		
		#region 生命周期函数
		protected virtual void Start()
		{
			m_player = GetComponent<Player>();
			m_pauser = LevelPauser.instance;
		}

		protected virtual void Update()
		{
			if (m_player.inputs.GetPauseDown())
			{
				var value = m_pauser.paused;
				m_pauser.Pause(!value);
			}
		}
		#endregion
	}
}
