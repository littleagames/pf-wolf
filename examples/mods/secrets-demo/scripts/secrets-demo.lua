-- The Secrets Demo's script: a word as each secret's found, "Secret 2 of 5", and a hint as the
-- level starts. game.onsecret is called for pushwalls and secret triggers alike.
--
-- game.stat("secret") is the game's own count: how many have been found on this level (this one
-- among them) and how many it has. Saved games keep it, so the script needs nothing of its own.

game.onlevel(function(reason, map)
  if map == "MAP01" and reason == "new" then
    game.message("Five secrets on this floor. Try the walls that look out of place.")
  end
end)

game.onsecret(function(player, x, y)
  local found, total = game.stat("secret")
  game.message("Secret " .. found .. " of " .. total .. " found!")
end)
