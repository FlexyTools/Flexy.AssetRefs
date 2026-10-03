using System.Collections;

namespace Flexy.AssetRefs.Editor;

public class RefsList: IEnumerable<AssetRef>, ITasksTabView
{
	private	List<AssetRef> 		_refs		= new(32);
	private	HashSet<AssetRef>?	_refsSet	= default;
	private	HashSet<AssetRef>	_expanded	= new(32);
		
	public	void	Add			( AssetRef @ref )				
	{
		if (@ref.IsNone)
			return;
		
		var assetType = AssetLoader.EditorGetAssetType(@ref);
			
		if (typeof(IAssetRefsSource).IsAssignableFrom(assetType))
		{
			if (_expanded.Add(@ref))
				AddRange(((IAssetRefsSource)AssetLoader.EditorLoadAssetRaw(@ref)!).CollectAssets());
			
			return;
		}
		
		_refs.Add(@ref);
		
		if (typeof(ScriptableObject).IsAssignableFrom(assetType) && _expanded.Add(@ref) && AssetLoader.EditorLoadAssetRaw(@ref) is { } asset)
			AddRange(RefsCollector.CollectRefsDeep(asset));
	}
	public	void	AddRange	( IEnumerable<AssetRef> list )	
	{
		foreach (var @ref in list)
			Add(@ref);
	}
	public	Boolean	Exists		( AssetRef @ref )				
	{
		if( _refsSet == null )
			_refsSet = new( _refs );
			
		return _refsSet.Contains( @ref );
	}
	public	void	Remove		( AssetRef @ref )				
	{
		_refs.Remove( @ref );
	}
	public	void	RemoveAt	( Int32 index )					
	{
		_refs.RemoveAt( index );
	}
	
	public IEnumerator<AssetRef>GetEnumerator	( )	=> _refs.GetEnumerator();
	IEnumerator IEnumerable		.GetEnumerator	( )	=> GetEnumerator();

	public VisualElement		CreateTabGui	( )	=> RefsTabGui.Create( "Refs List", this.Where( r => !r.IsNone ).Select( r => AssetDatabase.GUIDToAssetPath( r.Uid.ToGUID( ) ) ) );

	public static class Internal
	{
		public static void ReplaceRefs	( RefsList refs, List<AssetRef> list )
		{
			refs._refs.Clear();
			refs._refs.AddRange(list);
		}
	}
}