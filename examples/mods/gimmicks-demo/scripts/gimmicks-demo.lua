-- The Gimmicks Demo's messages: what to do as the level starts, and a word as each power-up
-- wears off (game.onpowerup).

game.onlevel(function(reason, map)
  if map == "MAP01" and reason == "new" then
    game.message("Pick up the power-ups. Next door, one trooper has his back to you: shoot his tank.")
  end
end)

local worn = {
  Morphine = "The Morphine wears off. You feel woozy.",
  NightEyes = "Night Eyes off: the dark comes back.",
  Focus = "Focus over: the enemy is back to full speed.",
}

game.onpowerup(function(player, name, started)
  if not started and worn[name] then
    game.message(worn[name])
  end
end)
