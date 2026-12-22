using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Порожня «коробка»: головний об'єкт файлу, в якому лежать сітки моделі. Завдяки атрибуту Unity зберігає
    /// такий файл у двійковому вигляді, а не текстом, — він удвічі менший.
    /// </summary>
    [PreferBinarySerialization]
    public class MeshBox : ScriptableObject
    {
    }
}
