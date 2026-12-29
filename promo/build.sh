#!/bin/zsh
# Compiles the promo renderer to the given path.
<<<<<<< HEAD
cd "$(dirname "$0")/../Sources" && swiftc -O -wmo -o "$1" Lang.swift Style.swift Pose.swift Rig.swift Renderer.swift Effects.swift Still.swift Follower.swift ../promo/main.swift
=======
cd "$(dirname "$0")/../Sources" && swiftc -O -wmo -o "$1" Style.swift Pose.swift Rig.swift Renderer.swift Effects.swift Still.swift Follower.swift TigerAnimation.swift ../promo/main.swift
>>>>>>> 5bf871e (Add color-matched tiger actions and normal cursor option)
