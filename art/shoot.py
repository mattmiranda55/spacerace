"""Renders pictures of whatever was built before it, for art/on-mini.sh. SHOW names the views, with commas between them. WIDE and SAMPLES set the size and the quality."""
for view_ in SHOW.split(','): shoot(view_.strip(), globals().get('WIDE', 1000), globals().get('SAMPLES', 24))
