-- Builds one enemy .aseprite from per-layer frame PNGs: <name>_<Layer>_<i>.png
local dir, name, out = app.params["dir"], app.params["name"], app.params["out"]
local w, h, n = tonumber(app.params["w"]), tonumber(app.params["h"]), tonumber(app.params["frames"])
local durs, pal = {}, {}
for d in string.gmatch(app.params["dur"], "[^,]+") do durs[#durs + 1] = tonumber(d) end
for c in string.gmatch(app.params["pal"], "[^,]+") do pal[#pal + 1] = c end

local spr = Sprite(w, h, ColorMode.RGB)
local order = { "Outline", "Main" }
local layers = { spr.layers[1] }
layers[1].name = order[1]
for i = 2, #order do layers[i] = spr:newLayer(); layers[i].name = order[i] end
for f = 2, n do spr:newEmptyFrame() end
for i, lname in ipairs(order) do
  for f = 1, n do
    spr:newCel(layers[i], f, Image{ fromFile = dir .. "/" .. name .. "_" .. lname .. "_" .. (f - 1) .. ".png" }, Point(0, 0))
  end
end
for f = 1, n do spr.frames[f].duration = durs[f] or 0.2 end
for nm, a, b in string.gmatch(app.params["tags"], "(%a+):(%d+)-(%d+)") do local t = spr:newTag(tonumber(a), tonumber(b)); t.name = nm; if nm ~= "idle" and nm ~= "charge" and nm ~= "roll" then t.repeats = 1 end end

local p = Palette(#pal + 1)
p:setColor(0, Color{ r = 0, g = 0, b = 0, a = 0 })
for i, hx in ipairs(pal) do
  p:setColor(i, Color{ r = tonumber(hx:sub(2,3),16), g = tonumber(hx:sub(4,5),16), b = tonumber(hx:sub(6,7),16) })
end
spr:setPalette(p)
spr:saveAs(out)
print("saved " .. out)
