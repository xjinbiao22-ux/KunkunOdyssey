using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	/*
	 使物体旋转的脚本
	 */

	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Rotator")]
	public class Rotator : MonoBehaviour
	{
		public Space space;
		public Vector3 eulers = new Vector3(0, -180, 0);

		protected virtual void LateUpdate()
		{
			transform.Rotate(eulers * Time.deltaTime, space);
		}
	}
}
