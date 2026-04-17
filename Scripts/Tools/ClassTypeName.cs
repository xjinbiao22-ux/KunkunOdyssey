using System;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    #region  自定义特性
    /*
     这个类的作用是：
                可以自定义特性
     而自定义特性的作用是：
                就是让加上这个特性的 MonoBehaviour 脚本中的公共字段 / 序列化字段，可以在Inspector自定义下拉列表中显示这个字段
     
     */
    #endregion
    
    /// <summary>
    /// 自定义属性，用于在 Inspector 中显示某个类型及其子类的类名选择器
    /// 继承自 PropertyAttribute，可以附加到字段上
    /// </summary>
    public class ClassTypeName : PropertyAttribute
    {
        #region  成员变量

        /// <summary>
        /// 存储允许选择的基类类型
        /// 只有继承自这个类型的类才会在选择器中显示
        /// </summary>
        public Type type;

        #endregion

        #region 构造函数，当Unity因为[CustomPropertyDrawer(typeof(ClassTypeName))]中的ClassTypeName标签，就要去实例化ClassTypeName类时，就要调用这里的构造函数
        /// <summary>
        /// 构造函数，指定允许的基类类型
        /// </summary>
        /// <param name="type">基类 Type 对象</param>
        public ClassTypeName(Type type)
        {
            this.type = type; // 保存传入的类型，供 PropertyDrawer 使用
        }
        #endregion
    }
}