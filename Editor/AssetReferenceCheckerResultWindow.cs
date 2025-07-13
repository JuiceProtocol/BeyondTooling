using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JuiceProtocol.BeyondTooling
{
	internal sealed class AssetReferenceCheckerResultWindow : EditorWindow
	{
		private const int SpawnOffset = 20;

		private bool _isPositionAdjusted;
		private Dictionary<string, List<string>> _results;
		private Vector2 _scroll;
		private Dictionary<string, string> _guidToAssetPath;
		private Dictionary<string, bool> _foldouts = new();
		private bool _findNotReferenced;

		public static void ShowWindow(
			Dictionary<string, List<string>> results,
			HashSet<string> inputGuids,
			bool findNotReferenced )
		{
			AssetReferenceCheckerResultWindow window = CreateInstance<AssetReferenceCheckerResultWindow>();
			window.titleContent = new GUIContent( "Asset Reference Checker" );
			window._results = results;
			window._findNotReferenced = findNotReferenced;

			window._guidToAssetPath = new Dictionary<string, string>();
			foreach( string guid in inputGuids )
			{
				string path = AssetDatabase.GUIDToAssetPath( guid );
				window._guidToAssetPath[guid] = path;
			}

			window.Show();
		}

		private void OnEnable()
		{
			minSize = new Vector2( 250, 365 );
		}

		private void OnGUI()
		{
			if( !_isPositionAdjusted )
			{
				Rect rect = position;
				rect.position += new Vector2( SpawnOffset, SpawnOffset );
				position = rect;
				_isPositionAdjusted = true;
			}

			if( _results == null || _guidToAssetPath == null )
			{
				EditorGUILayout.LabelField( "No results to show." );
				return;
			}

			if( _findNotReferenced )
			{
				EditorGUILayout.LabelField( "Assets with no references:" );
				foreach( string guid in _guidToAssetPath.Keys )
				{
					if( _results.TryGetValue( guid, out List<string> _ ) )
						continue;
					GUILayout.BeginHorizontal();
					GUILayout.Space( 20 );
					string assetPath = _guidToAssetPath[guid];
					Object asset = AssetDatabase.LoadAssetAtPath<Object>( assetPath );
					if( GUILayout.Button( assetPath, EditorStyles.objectField ) )
					{
						EditorGUIUtility.PingObject( asset );
						Selection.activeObject = asset;
					}
					GUILayout.EndHorizontal();
				}
				return;
			}

			_scroll = EditorGUILayout.BeginScrollView( _scroll );

			foreach( string guid in _guidToAssetPath.Keys )
			{
				string assetPath = _guidToAssetPath[guid];
				Object asset = AssetDatabase.LoadAssetAtPath<Object>( assetPath );

				EditorGUILayout.Space( 6 );

				GUILayout.BeginHorizontal();
				EditorGUILayout.LabelField( "Search results for: ", EditorStyles.boldLabel );

				if( GUILayout.Button( assetPath, EditorStyles.objectField ) )
				{
					EditorGUIUtility.PingObject( asset );
					Selection.activeObject = asset;
				}
				GUILayout.EndHorizontal();

				if( !_results.TryGetValue( guid, out List<string> matches ) )
					matches = new List<string>();

				if( matches.Count <= 0 )
				{
					EditorGUILayout.HelpBox( "No references found.", MessageType.Warning );
				}
				else
				{
					_foldouts.TryGetValue( guid, out bool foldoutState );
					foldoutState = EditorGUILayout.Foldout( foldoutState, $"References ({matches.Count}):" );
					_foldouts[guid] = foldoutState;

					if( foldoutState )
					{
						foreach( string match in matches )
						{
							Object matchObj = AssetDatabase.LoadMainAssetAtPath( match );
							GUILayout.BeginHorizontal();
							GUILayout.Space( 20 );

							if( GUILayout.Button( match, EditorStyles.objectField ) )
							{
								EditorGUIUtility.PingObject( matchObj );
								Selection.activeObject = matchObj;
							}

							GUILayout.EndHorizontal();
						}
					}
				}

				EditorGUILayout.Space( 8 );
				EditorGUILayout.LabelField( "", GUI.skin.horizontalSlider );
			}

			EditorGUILayout.EndScrollView();
		}
	}
}