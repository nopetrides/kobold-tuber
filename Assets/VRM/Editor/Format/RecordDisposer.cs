using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace VRM
{
	/// <summary>
	///     UndoをGroupを開始して、DisposeでUndoする。
	///     using で使うのを想定。
	///     using ブロック内で Undo されるべき操作をする。
	/// </summary>
	public struct RecordDisposer : IDisposable
	{
		private readonly int _group;

		public RecordDisposer(Object[] objects, string msg)
		{
			Undo.IncrementCurrentGroup();
			_group = Undo.GetCurrentGroup();
			Undo.RecordObjects(objects, msg);
		}

		public void Dispose()
		{
			Undo.RevertAllDownToGroup(_group);
		}
	}
}
