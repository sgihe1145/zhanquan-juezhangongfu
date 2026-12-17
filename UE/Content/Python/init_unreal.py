"""Delay map generation until the editor and asset registry are ready."""
import unreal
import traceback

_ticks = 0
def _startup(delta):
    global _ticks
    _ticks += 1
    if _ticks < 12 or unreal.AssetRegistryHelpers.get_asset_registry().is_loading_assets():
        return
    unreal.unregister_slate_post_tick_callback(_handle)
    try:
        import northline_scene
        northline_scene.open_or_build()
    except Exception:
        unreal.log_error('Northline setup stopped. See README.md.\n' + traceback.format_exc())

if not getattr(unreal, "is_running_commandlet", lambda: False)():
    _handle = unreal.register_slate_post_tick_callback(_startup)
