using System.Collections;

namespace Flexy.AssetRefs.Editor;

public class SceneList: IEnumerable<SceneRef>, ITasksTabView
{
	private		List<SceneRef> 		_refs		= new(32);
	private		HashSet<SceneRef>?	_refsSet	= default;
		
	public		void		Add			( SceneRef @ref )					
	{
		if (@ref.IsNone)
			return;
		
		_refs.Add(@ref);
	}
	public		void		AddRange	( IEnumerable<SceneRef> list )		
	{
		foreach (var @ref in list)
			Add(@ref);
	}
	public		Boolean		Exists		( SceneRef @ref )					
	{
		if (_refsSet == null)
			_refsSet = new(_refs);
			
		return _refsSet.Contains(@ref);
	}
	public		void		Remove		( SceneRef @ref )					
	{
		_refs.Remove(@ref);
	}
	public		void		RemoveAt	( Int32 index )						
	{
		_refs.RemoveAt(index);
	}

	public		String[]	GetBuildScenes		( Boolean addUnitySceneListScenes = false )	
	{
		var scenes		= new List<String>();

		if (addUnitySceneListScenes)
		{
			var buildScenes	= EditorBuildSettings.scenes;
			foreach (var scene in buildScenes)
				if (scene.enabled)
					scenes.Add(scene.path);
		}
        
		AddScenesToList(scenes);
        
		return scenes.Distinct().ToArray();
	}
	public		void		AddScenesToList		( List<String> scenes )				
	{
		foreach (var scn in _refs)
			scenes.Add( AssetDatabase.GUIDToAssetPath(scn.Uid.ToGUID()) );
	}
	
	public IEnumerator<SceneRef>GetEnumerator	( )	=> _refs.GetEnumerator();
	IEnumerator IEnumerable		.GetEnumerator	( )	=> GetEnumerator();

	public VisualElement		CreateTabGui	( )	=> RefsTabGui.Create( "Scene List", this.Where( r => !r.IsNone ).Select( r => AssetDatabase.GUIDToAssetPath( r.Uid.ToGUID( ) ) ) );

	public static class Internal
	{
		public static void ReplaceRefs	( SceneList refs, List<SceneRef> list )
		{
			refs._refs.Clear();
			refs._refs.AddRange(list);
		}
	}
}