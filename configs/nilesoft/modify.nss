// Rectify11 Neo — Balanced Minimal & Clean Context Menu Rules

// Remove noisy/unused system items
modify(mode=mode.multiple
	where=this.id(id.restore_previous_versions, id.cast_to_device)
	vis=vis.remove)

// Keep Empty Recycle Bin at the top of Recycle Bin menu
modify(type="recyclebin" where=window.is_desktop and this.id==id.empty_recycle_bin pos=1 sep)

// Consolidate Terminal entries into the single Terminal > submenu
modify(where=str.equals(this.name, ["open in terminal", "open linux shell here"]) || this.id==id.open_powershell_window_here
	pos="bottom" menu=title.terminal)

// Consolidate Pin/Unpin, PowerToys helpers, NVIDIA, and secondary folder actions into Tools >
modify(find="pin*" pos="bottom" menu="Tools")
modify(find="unpin*" pos="bottom" menu="Tools")
modify(where=this.id==id.copy_as_path menu="Tools")
modify(type="dir.back|drive.back" where=this.id==id.customize_this_folder pos="bottom" menu="Tools")
modify(find="open in new window" menu="Tools")
modify(find="*powerrename*" menu="Tools")
modify(find="*file locksmith*" menu="Tools")
modify(find="*image resizer*" menu="Tools")
modify(find="*nvidia*" menu="Tools")

// Consolidate infrequent & third-party cloud/security entries into More options >
modify(mode=mode.multiple
	where=this.id(
		id.send_to,
		id.share,
		id.create_shortcut,
		id.set_as_desktop_background,
		id.rotate_left,
		id.rotate_right,
		id.map_network_drive,
		id.disconnect_network_drive,
		id.format,
		id.eject,
		id.give_access_to,
		id.include_in_library,
		id.print
	)
	pos=1 menu=title.more_options)

modify(find="*microsoft defender*" menu=title.more_options)
modify(find="*jioaicloud*" menu=title.more_options)
modify(find="*private share*" menu=title.more_options)
modify(find="*share as link*" menu=title.more_options)
modify(find="*always keep on this device*" menu=title.more_options)
modify(find="*free up space*" menu=title.more_options)

// Clean developer clutter (still available via Shift+Right-Click Develop > or Terminal >)
modify(find="open with visual studio" vis=vis.remove)
modify(find="open git gui here" vis=vis.remove)
modify(find="open git bash here" vis=vis.remove)
