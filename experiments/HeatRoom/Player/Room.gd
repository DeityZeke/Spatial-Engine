extends Control

const INK = Color("#eef5ff")
const DIM = Color("#9db2c9")
const LINE = Color("#2b4057")
const MINT = Color("#54e2c6")
const AMBER = Color("#ffc26f")
const FRONT = Rect2(52, 162, 800, 500)
const PLAN = Rect2(936, 162, 352, 264)
const TRACK = Rect2(52, 764, 1256, 6)
const STOPS = [0.0, 0.5, 1.0, 2.0, 4.0, 8.0, 16.0]
const COLORS = ["#163562", "#205da1", "#238fc4", "#36cbb7", "#ffcd63", "#ff6943", "#a51c47"]
const PHASES = {"Rise":"Plume rise", "Spread":"Ceiling spread", "Fill":"Room filling",
	"Accumulate":"Heat accumulation", "Settle":"Settling", "Hold":"Two-second hold", "Cool":"Dissipation"}

var run: Dictionary
var frames: Array
var segments: Array
var cursor := 0.0
var index := 0
var playing := true
var dragging := false
var arrows := true
var speed := 1.0
var front_image := Image.create(16, 10, false, Image.FORMAT_RGB8)
var plan_image := Image.create(16, 12, false, Image.FORMAT_RGB8)
var front_texture: ImageTexture
var plan_texture: ImageTexture
var verify := ""
var test_frames := 0
var started := 0
var load_ms := 0.0
var lookup: Array[Color] = []

func _ready():
	var begin := Time.get_ticks_usec()
	var path := ProjectSettings.globalize_path("res://").path_join("../Results/replay.json.gz")
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--replay="):
			path = arg.trim_prefix("--replay=")
		if arg.begins_with("--verify="):
			verify = arg.trim_prefix("--verify=")
	var bytes := FileAccess.get_file_as_bytes(path)
	if bytes.is_empty():
		push_error("Missing HeatRoom recording at " + path)
		get_tree().quit(1)
		return
	run = JSON.parse_string(bytes.decompress_dynamic(32000000, FileAccess.COMPRESSION_GZIP).get_string_from_utf8())
	frames = run.Frames
	var settle: float = frames[frames.find_custom(func(f): return f.Phase == "Settle")].Time
	# Playback seconds, simulated seconds. Keep the hold at real time at default speed.
	segments = [[0.0,0.0], [12.0,30.0], [20.0,120.0], [31.0,settle],
		[39.0,run.Hold], [41.0,run.Off], [45.0,run.Off+30.0], [65.0,frames.back().Time]]
	for j in 1601:
		var k := 0
		while k < 5 and j > STOPS[k+1]*100:
			k += 1
		var t := inverse_lerp(float(STOPS[k]), float(STOPS[k+1]), j/100.0)
		lookup.append(Color(COLORS[k]).lerp(Color(COLORS[k+1]),t))
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	front_texture = ImageTexture.create_from_image(front_image)
	plan_texture = ImageTexture.create_from_image(plan_image)
	load_ms = (Time.get_ticks_usec()-begin)/1000.0
	if verify:
		print("Replay loaded %d snapshots in %.2f ms" % [frames.size(),load_ms])
		if frames.back().Max > 20.1 or run.Off-run.Hold != 2:
			get_tree().quit(1)
			return
		for f in frames:
			if (f.Watts > 0) != (f.Time < run.Off) or f.Top.size() != 192 or f.Front.size() != 160:
				get_tree().quit(1)
				return
		if DisplayServer.get_name() != "headless":
			RenderingServer.frame_post_draw.connect(capture)

func capture():
	if test_frames in [30, 158, 261]:
		var path := verify.path_join("frame-%d.png" % test_frames)
		if get_viewport().get_texture().get_image().save_png(path) != OK:
			push_error("Cannot write " + path)

func _process(delta):
	if frames.is_empty():
		return
	if verify:
		if test_frames == 0:
			started = Time.get_ticks_usec()
		if test_frames == 261:
			var duration := (Time.get_ticks_usec()-started)/1000000.0
			var result := "Godot %s  %s  261 frames in %.3f s, %.2f FPS, peak static %.2f MiB" % (
				[Engine.get_version_info().string, DisplayServer.get_name(), duration, 261/duration,
				OS.get_static_memory_peak_usage()/1048576.0])
			print(result)
			var log_file := FileAccess.open(verify.path_join("Player.txt"),FileAccess.WRITE)
			log_file.store_line(result)
			log_file.store_line("Replay loaded %d snapshots in %.2f ms." % [frames.size(),load_ms])
			log_file.store_line(RenderingServer.get_video_adapter_name())
			log_file.close()
			get_tree().quit()
			return
		cursor = test_frames/4.0
		test_frames += 1
	elif playing and not dragging:
		cursor = minf(65, cursor+delta*speed)
		if cursor == 65:
			playing = false
	queue_redraw()

func toggle():
	if cursor >= 65:
		cursor = 0
	playing = not playing

func _input(event):
	if verify:
		return
	if event is InputEventKey and event.pressed:
		match event.keycode:
			KEY_SPACE: toggle()
			KEY_R: cursor = 0; playing = true
			KEY_V: arrows = not arrows
			KEY_LEFT: cursor = maxf(0,cursor-1)
			KEY_RIGHT: cursor = minf(65,cursor+1)
			KEY_UP: speed = minf(4,speed*2)
			KEY_DOWN: speed = maxf(0.25,speed/2)
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		dragging = event.pressed and TRACK.grow(20).has_point(event.position)
		if event.pressed and event.position.y > 805:
			if event.position.x >= 52 and event.position.x <= 158: toggle()
			elif event.position.x >= 170 and event.position.x <= 276: cursor = 0; playing = true
			elif event.position.x >= 288 and event.position.x <= 394: speed = speed*2 if speed < 4 else 0.25
	if dragging and (event is InputEventMouseMotion or event is InputEventMouseButton):
		cursor = 65*clampf((event.position.x-TRACK.position.x)/TRACK.size.x,0,1)

func label(x: float,y: float,s: String,px:=17,color:=INK,align:=false):
	var font := ThemeDB.fallback_font
	if align:
		x -= font.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,px).x
	draw_string(font,Vector2(x,y),s,HORIZONTAL_ALIGNMENT_LEFT,-1,px,color)

func clock(seconds: float) -> String:
	var ticks := roundi(seconds*10)
	return "%02d:%02d:%02d.%d" % [ticks/36000,ticks/600%60,ticks/10%60,ticks%10]

func heat(t: float) -> Color:
	return lookup[clampi(roundi(t/10),0,1600)]

func field(image: Image, texture: ImageTexture, area: Rect2, a: Array, b: Array, mix: float):
	for j in a.size():
		image.set_pixel(j%16,image.get_height()-1-j/16,heat(lerpf(a[j],b[j],mix)))
	texture.update(image)
	draw_rect(area.grow(5), LINE)
	draw_texture_rect(texture,area,false)

func value(key: String, mix: float) -> float:
	return lerpf(frames[index][key],frames[index+1][key],mix)

func _draw():
	if frames.is_empty():
		return
	var k := 0
	while k < segments.size()-2 and cursor >= segments[k+1][0]:
		k += 1
	var from: Array = segments[k]
	var to: Array = segments[k+1]
	var time := remap(cursor,from[0],to[0],from[1],to[1])
	while index < frames.size()-2 and time >= frames[index+1].Time:
		index += 1
	while index > 0 and time < frames[index].Time:
		index -= 1
	var a: Dictionary = frames[index]
	var b: Dictionary = frames[index+1]
	var mix := clampf(inverse_lerp(a.Time,b.Time,time),0,1)
	var watts: float = value("Watts",mix) if a.Phase == b.Phase else a.Watts
	var phase: String = PHASES[a.Phase] if cursor < 65 else "Ambient reached"
	var accent := AMBER if watts > 0 else MINT

	draw_rect(Rect2(0,0,1360,880), Color("#0c1726"))
	label(48,41,"SPATIAL   /   CORE.NEXT                                     01    •    THERMAL TRANSPORT",15,MINT)
	label(48,90,"Single-source room",36)
	label(645,85,phase,24,accent,true)
	label(855,84,"%d W" % roundi(watts) if watts>0 else "OFF",24,accent,true)
	label(1308,43,"SIMULATED TIME",14,DIM,true)
	label(1308,90,clock(time),37,INK,true)
	draw_line(Vector2(52,110),Vector2(1308,110),LINE,2)
	label(52,143,"VERTICAL SECTION    /    4.0 × 2.5 m",15,DIM)
	label(852,143,"Air velocity    •    z = 1.375 m",15,DIM,true)
	label(936,143,"CEILING PLAN    /    4.0 × 3.0 m",15,DIM)
	field(front_image,front_texture,FRONT,a.Front,b.Front,mix)
	field(plan_image,plan_texture,PLAN,a.Top,b.Top,mix)
	# Project the physical x and y components onto the section.
	if arrows:
		for j in 160:
			var flow := Vector2(lerpf(a.Across[j],b.Across[j],mix),-lerpf(a.Up[j],b.Up[j],mix))
			if flow.length() < 3: continue
			var unit := flow.normalized()
			var tail := FRONT.position+Vector2(25+50*(j%16),475-50*(j/16))
			var size := clampf(2*sqrt(flow.length()),6,37)
			var tip := tail+unit*size*0.5
			for color in [Color(0.02,0.11,0.22,0.48),Color(1,1,1,0.9)]:
				var width := 3.3 if color.r < 1 else 1.4
				draw_line(tail-unit*size*0.5,tip,color,width,true)
				for signum in [-1,1]:
					draw_line(tip,tip-unit.rotated(signum*0.6)*minf(size*0.45,7),color,width,true)
	draw_rect(Rect2(202,653,200,11),Color("#1a2030"))
	draw_rect(Rect2(204,655,196,7),accent if watts>0 else DIM)
	draw_dashed_line(Vector2(936,305),Vector2(1288,305),Color(1,1,1,0.8),1.5,6)
	draw_rect(Rect2(1002,250,88,88),Color(0.04,0.13,0.22,0.8),false,2)
	label(936,461,"Room mean",18,DIM)
	label(1290,466,"%.2f °C" % value("Mean",mix),28,INK,true)
	var metrics := [
		["Air range","%.2f – %.2f °C" % [value("Min",mix),value("Max",mix)]],
		["Liner mean","%.2f °C" % value("Wall",mix)],
		["Air ≥ 21 °C","%.1f %%" % value("Fill",mix)],
		["Peak updraft","%.3f m/s" % value("Rise",mix)]]
	for j in metrics.size():
		var y := 507+38*j
		label(936,y,metrics[j][0],17,DIM)
		label(1290,y,metrics[j][1],18,INK,true)
	draw_rect(Rect2(936,650,352,8),LINE)
	draw_rect(Rect2(936,650,3.52*value("Fill",mix),8),MINT)

	for j in 6:
		for n in 64:
			draw_rect(Rect2(52+j*100+n*1.5625,692,2,9),Color(COLORS[j]).lerp(Color(COLORS[j+1]),n/64.0))
	for j in 7:
		label(44+j*100,724,("%.1f" if j==1 else "%.0f") % (20+STOPS[j]),14,DIM)
	label(687,724,"°C",14,DIM)
	label(1308,708,"%d Hz    /    %d ticks    /    %.2f s compute    /    %.1f MiB peak" %
		[run.Hz,run.Ticks,run.Seconds,run.Ram],16,DIM,true)
	draw_rect(TRACK,LINE)
	draw_rect(Rect2(52,764,1256*cursor/65,6),MINT)
	for marker in segments:
		var x: float = 52+1256*marker[0]/65
		draw_line(Vector2(x,760),Vector2(x,774),INK,1)
	draw_circle(Vector2(52+1256*cursor/65,767),8,MINT)
	for pair in [[52,"Start"],[271,"30 s"],[420,"2 min"],[620,"Settle"],[765,"Hold"],[834,"Off"],[1228,"Ambient"]]:
		label(pair[0],797,pair[1],14,DIM)
	for button in [[52,"Pause" if playing else "Play"],[170,"Restart"],[288,"%s×" % speed]]:
		draw_rect(Rect2(button[0],815,106,43),Color("#1a3047"))
		label(button[0]+18,844,button[1],17,INK)
	label(420,844,"Space   play / pause       ← →   seek       ↑ ↓   speed       V   flow",16,DIM)
	label(1308,844,"%.1f× simulated time" % (speed*(to[1]-from[1])/(to[0]-from[0])),17,MINT,true)
