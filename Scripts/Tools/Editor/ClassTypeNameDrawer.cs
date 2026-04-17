using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PLAYERTWO.PlatformerProject
{
    /*
     「继承 PropertyAttribute 创建自定义特性」的完整流程：
     步骤 1：创建自定义特性（继承 PropertyAttribute）
     步骤 2：创建属性绘制器（关联 PropertyDrawer）
     步骤 3：在业务脚本中使用自定义特性
     
     因为创建自定义特性：[ClassTypeName(typeof(类名))]
     所以接下来，这段代码是一个自定义的 PropertyDrawer（属性绘制器），它的作用是在 Unity Inspector 面板中，
                                                            为标记了 [ClassTypeName] 特性的字符串字段绘制一个下拉列表，
                                                            列表项会自动填充「继承自指定父类型的所有子类」，
                                                            且子类名称会格式化为更友好的显示样式（驼峰转空格），
                                                            最终选择后会把子类的完整命名空间 + 类名赋值给字符串字段。
     */
    
    
    
    /// <summary>
    /// 自定义属性绘制器（PropertyDrawer）
    /// 用于在 Inspector 中显示 ClassTypeName 类型的下拉列表
    /// 下拉列表内容为指定基类的所有子类
    /// </summary>
    [CustomPropertyDrawer(typeof(ClassTypeName))]
    public class ClassTypeNameDrawer : PropertyDrawer
    {
        #region 成员变量
        
        #region 用来装，PropertyDrawer 中的 attribute，因为ClassTypeName继承了PropertyAttribute，之后可以强制类型转换，转换为ClassTypeName，转换后，就存储于ClassTypeName 特性实例，
        //当前属性对应的 ClassTypeName 特性实例
        protected ClassTypeName m_classTypeName;
        #endregion

        #region 用来装，继承指定「父类型ClassTypeName」的类型的完整命名空间名称
        // 子类的完整命名空间名称列表（如 "Namespace.MyClass"）
        protected List<string> m_names;
        #endregion

        #region 用来装，格式化后的子类名称列表（只显示类名，并在驼峰字母之间加空格）
        //格式化后的子类名称列表（只显示类名，并在驼峰字母之间加空格）
        protected List<string> m_formatedNames;
        #endregion

        #region 是否已经初始化标记，避免重复初始化

        protected bool m_initialized = false;

        #endregion
        
        #endregion

        #region 初始化
        /// <summary>
        /// 初始化子类名称列表
        /// </summary>
        protected virtual void Initialize()
        {
            #region 第一步：将 PropertyDrawer 内置的 attribute 转换为自定义的 ClassTypeName 类型
            
            /*
             因为ClassTypeNameDrawer继承了PropertyDrawer
             而ClassTypeNameDrawer类的标签[CustomPropertyDrawer(typeof(类型))]中的类型为ClassTypeName
             所以Unity编辑器，会拿到标记字段时传入的[CustomPropertyDrawer(typeof(类型))]中的ClassTypeName类型
             
             所以unity就会去找所有继承自该父类型的子类，并会自动创建 ClassTypeName 的实例，并把这个实例赋值给 PropertyDrawer 中的 attribute 变量
             所以我们这里要强制将 attribute 强制类型转换为你的自定义特性类型ClassTypeName，才会得到拿到标记字段时传入的值（这步就是获取所有继承自该父类型的子类。）
             */
            
            m_classTypeName = (ClassTypeName)attribute;
            #endregion

            #region 第二步：获取当前 AppDomain 中所有程序集的所有类型，筛选出继承自指定父类型的所有子类，（比如：继承指定「父类型classTypeName」的类型

            //获取当前 AppDomain 中所有程序集的所有类型，并筛选出指定基类的子类
            var classes = System.AppDomain.CurrentDomain.GetAssemblies() // 获取所有已加载程序集
                            .SelectMany(assembly => assembly.GetTypes())                             // SelectMany会把多个集合合并成一个一维集合，而Select会返回集合的集合，所以SelectMany会扁平化所有程序集中的类型（只返回一个一维集合）
                            .Where(type => type.IsSubclassOf(m_classTypeName.type));                 // 筛选出指定父类的子类

            #endregion

            #region 第三步：提取子类的「完整类型名」（命名空间+类名），存入m_names（用于赋值）
            
            m_names = classes
                .Select(type => type.ToString()) // "Namespace.ClassName"
                .ToList();

            #endregion

            #region 第三步：提取子类名并格式化（驼峰转空格），存入m_formatedNames（用于显示）
            
            m_formatedNames = classes
                .Select(type => type.Name) // 只取类名
                .Select(name => Regex.Replace(name, "(\\B[A-Z])", " $1")) // 驼峰转空格
                .ToList();            

            #endregion
        }
        #endregion

        #region 初始化字段默认值
        /// <summary>
        /// 初始化属性值
        /// 如果属性为空字符串，则默认选择列表中的第一个子类，就比如一般下拉菜单里，都会有一个默认的值，这里就是定义默认值为第一个选项
        /// </summary>
        /// <param name="property">SerializedProperty 对象</param>
        protected virtual void InitializeProperty(SerializedProperty property)
        {
            if (property.stringValue.Length == 0)
            {
                property.stringValue = m_names[0];
            }
        }
        #endregion

        #region 绘制 Inspector 下拉列表（UI 渲染核心）
        
        /*
         * 首先先明白：下拉框有两个部分：1、字段标签；2、下拉框
         *
         * 然后每次渲染下拉列表 GUI，就是从渲染，标签、下拉列表(下拉列表，要初始化当前是选择那个选项，然后将选项的值拿出来)
         */
        
        /// <summary>
        /// 绘制 Inspector 下拉列表 GUI
        /// </summary>
        /// <param name="position">Unity 分配的绘制区域</param>
        /// <param name="property">当前属性</param>
        /// <param name="label">显示标签</param>
        protected virtual void HandleGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // 安全校验：如果当前字段的值不在m_names列表中（比如手动改了无效值），直接不绘制
            if (!m_names.Contains(property.stringValue)) return;

            #region 步骤1：找到当前字段值在m_names中的索引（比如选中的是第二个子类，索引就是1）
            var current = m_names.IndexOf(property.stringValue);
            #endregion 
            
            #region 步骤2：绘制字段标签（比如字段名 "CurrentState"），并调整绘制区域（该方法可以避免标签和下拉框位置重叠，使得下拉框在标签的下方
            position = EditorGUI.PrefixLabel(position, label);
            #endregion

            #region 步骤3：绘制下拉列表（Popup）并获取用户选择的新索引：
            //参数：
            //     参数1：制区域、
            //     参数2：当前选中索引，当前选中索引，就会高亮
            //     参数3：显示用的名称数组
            //返回值：
            //      返回用户新选中的索引
            var selected = EditorGUI.Popup(position, current, m_formatedNames.ToArray());
            #endregion
            
            #region 步骤4：将选中项对应的「完整类型名」赋值给字段（关键：显示的是格式化名，存储的是完整类型名）
            property.stringValue = m_names[selected];
            #endregion
        }
        #endregion

        #region unity渲染下拉列表的入口函数
        /// <summary>
        /// Unity 内置 OnGUI 方法，这是 PropertyDrawer 的核心入口方法，Unity 每次刷新 Inspector 面板时都会调用：
        /// </summary>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // 第一次绘制时初始化
            if (!m_initialized)
            {
                m_initialized = true;
                Initialize();
            }

            // 确保有子类可供选择
            if (m_names.Count > 0)
            {
                // 初始化属性值
                InitializeProperty(property);

                // 绘制下拉列表 GUI
                HandleGUI(position, property, label);
            }
        }
        #endregion
    }
}
