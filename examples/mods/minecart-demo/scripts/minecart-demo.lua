-- The Minecart Demo's one action: a cart whose guard is dead coasts to the middle of the tile it's
-- heading for, and stops there.
--
-- A dead cart is in the way (KEEPSOLID), but an enemy only ever holds one tile. A cart left between
-- two would hold just the one ahead, and the next cart would park halfway inside it.
--
-- self.tilex and self.tiley are the tile it's on its way to. Once this frame's roll would reach the
-- middle of that (or it's waiting there already), it goes no further than that.
function A_StopOnTile(self, state)
  local dx, dy = self.tilex + 0.5 - self.x, self.tiley + 0.5 - self.y
  if math.abs(dx) + math.abs(dy) <= game.tics() * self.speed / 65536 then
    self:move(dx, dy)
    self:jump(state)
  end
end
