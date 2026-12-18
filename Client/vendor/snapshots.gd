extends RefCounted
## Adapted from NovemberDev's GameInstanceClient (MIT, see legal/Snapshot.txt).
## https://github.com/NovemberDev/novemberdev_multiplayer_godot/tree/a10d9c4ca8fbbadd9dfcd6253c464994f176f93b
## Godot 4 port. Render two 20 Hz intervals behind the host, separately per remote slot.
const INTERPOLATION_TIME = .1
var snapshot_buffer: Array = []
var current_client_time := 0.


func push(clock: float, data: Array):
	if not snapshot_buffer.is_empty():
		var last = snapshot_buffer.back()
		if clock <= last.time:
			return
		if clock - last.time > .32 or data[0].distance_to(last.p) > 3.7:
			snapshot_buffer.clear()
	if snapshot_buffer.is_empty():
		current_client_time = clock
	else:
		current_client_time = clampf(lerpf(current_client_time, clock, .18), clock - .06, clock + .06)
	snapshot_buffer.append({"time":clock, "p":data[0], "v":data[1], "yaw":data[2], "pitch":data[3]})
	if snapshot_buffer.size() > 8:
		snapshot_buffer.pop_front()


func advance(actor, delta: float):
	if snapshot_buffer.is_empty():
		return
	current_client_time += delta
	var rendering_time = current_client_time - INTERPOLATION_TIME
	while snapshot_buffer.size() > 2 and rendering_time >= snapshot_buffer[1].time:
		snapshot_buffer.pop_front()
	var a = snapshot_buffer[0]
	var b = snapshot_buffer[mini(1,snapshot_buffer.size()-1)]
	var f = clampf((rendering_time-a.time) / maxf(.0001,b.time-a.time),0.,1.)
	actor.position = a.p.lerp(b.p,f)
	actor.velocity = a.v.lerp(b.v,f)
	actor.rotation.y = lerp_angle(a.yaw,b.yaw,f)
	actor.tilt = lerpf(a.pitch,b.pitch,f)
