using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JuiceProtocol.BeyondTooling
{
	internal static class AssetReferenceCheckerProjectSettings
	{
		[SettingsProvider]
		public static SettingsProvider CreateProvider()
		{
			SettingsProvider provider = new( "Project/BeyondTooling/Asset Reference Checker", SettingsScope.Project )
			{
				label = "Asset Reference Checker",
				guiHandler = _ =>
				{
					AssetReferenceCheckerSettings settings = AssetReferenceCheckerSettings.instance;

					EditorGUILayout.LabelField( "File Extensions to Search:", EditorStyles.boldLabel );
					EditorGUI.indentLevel++;
					for( int i = 0; i < settings.FileExtensions.Count; i++ )
					{
						EditorGUILayout.BeginHorizontal();
						settings.FileExtensions[i] = EditorGUILayout.TextField( settings.FileExtensions[i] );

						if( GUILayout.Button( "Remove", GUILayout.Width( 60 ) ) )
						{
							settings.FileExtensions.RemoveAt( i );
							settings.SaveSettings();
							break;
						}
						EditorGUILayout.EndHorizontal();
					}
					
					if (settings.FileExtensions.Count == 0)
					{
						GUI.enabled = false;
						EditorGUILayout.TextField( "All" );
						GUI.enabled = true;
						EditorGUILayout.HelpBox( "This can be very slow. Think about limiting it specific file extensions.", MessageType.Warning );
					}

					EditorGUI.indentLevel--;

					EditorGUILayout.Space();

					if( GUILayout.Button( "Add Extension" ) )
					{
						settings.FileExtensions.Add( ".new" );
						settings.SaveSettings();
					}

					EditorGUILayout.Space();
					
					EditorGUILayout.LabelField( "Paths to Search:", EditorStyles.boldLabel );
					EditorGUI.indentLevel++;
					for( int i = 0; i < settings.PathsToSearch.Count; i++ )
					{
						EditorGUILayout.BeginHorizontal();
						settings.PathsToSearch[i] = EditorGUILayout.TextField( settings.PathsToSearch[i] );

						if( GUILayout.Button( "Remove", GUILayout.Width( 60 ) ) )
						{
							settings.PathsToSearch.RemoveAt( i );
							settings.SaveSettings();
							break;
						}
						EditorGUILayout.EndHorizontal();
					}
					
					if (settings.PathsToSearch.Count == 0)
					{
						GUI.enabled = false;
						EditorGUILayout.TextField( "All" );
						GUI.enabled = true;
						EditorGUILayout.HelpBox( "This can be very slow. Think about limiting it to specific paths.", MessageType.Warning );
					}
					
					EditorGUI.indentLevel--;

					if( GUILayout.Button( "Add Path" ) )
					{
						settings.FileExtensions.Add( "Assets/" );
						settings.SaveSettings();
					}

					EditorGUILayout.Space();
					if( GUILayout.Button( "Restore Defaults" ) )
					{
						settings.RestoreDefaults();
						settings.SaveSettings();
					}

					if( GUI.changed )
					{
						settings.SaveSettings();
					}
				},
				keywords = new HashSet<string>
				{
					"Asset",
					"Reference",
					"Checker",
					"Search",
					"Extensions",
					"BeyondTooling",
					"Path",
				},
			};

			return provider;
		}
	}
}