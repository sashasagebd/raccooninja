-- Builds an animated .aseprite from per-layer frame PNGs (<Layer>_<i>.png) and manifest.json (frames, durations, tags).
local dir, out = app.params["dir"], app.params["out"]
local f = io.open(dir .. "/manifest.json"); local m = json.decode(f:read("a")); f:close()
local spr = Sprite(48, 48, ColorMode.RGB)
local layers = { spr.layers[1] }
layers[1].name = m.layers[1]
for i = 2, #m.layers do layers[i] = spr:newLayer(); layers[i].name = m.layers[i] end
for i = 2, m.frames do spr:newEmptyFrame() end
for li, name in ipairs(m.layers) do
  for fi = 1, m.frames do
    spr:newCel(layers[li], fi, Image{ fromFile = dir .. "/" .. name .. "_" .. (fi - 1) .. ".png" }, Point(0, 0))
  end
end
for fi = 1, m.frames do spr.frames[fi].duration = m.dur[fi] end
for _, t in ipairs(m.tags) do
  local tag = spr:newTag(t.a, t.b)
  tag.name = t.name
  if not t.loop then tag.repeats = 1 end -- play once (Unity's importer makes these non-looping clips)
end
local pal = Palette(#m.pal + 1)
pal:setColor(0, Color{ r = 0, g = 0, b = 0, a = 0 })
for i, h in ipairs(m.pal) do
  pal:setColor(i, Color{ r = tonumber(h:sub(2,3),16), g = tonumber(h:sub(4,5),16), b = tonumber(h:sub(6,7),16) })
end
spr:setPalette(pal)
spr:saveAs(out)
print("saved " .. out .. " (" .. m.frames .. " frames, " .. #m.tags .. " tags)")
