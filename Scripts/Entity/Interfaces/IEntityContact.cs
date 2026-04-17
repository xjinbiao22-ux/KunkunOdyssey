namespace PLAYERTWO.PlatformerProject
{
    #region 有与player产生碰撞效果的都要继承该接口
    public interface IEntityContact
	{
		public void OnEntityContact(EntityBase entity);
	}
    #endregion
}
