export async function compareLayouts(page, name, fits) {
  const original = page.viewportSize();
  const sizes =
    original.width === 1280
      ? [original, { width: 1892, height: 944 }]
      : [original];
  for (const size of sizes) {
    if (size !== original) await page.setViewportSize(size);
    await fits();
    if (process.env.ESTUDY_SHOTS) {
      await page.evaluate(() =>
        Promise.all(
          document
            .getAnimations()
            .filter(a => a.effect.getTiming().iterations !== Infinity)
            .map(a => a.finished.catch(() => {}))
        )
      );
      await page.screenshot({
        path: '/tmp/estudy-' + name + '-' + size.width + '.png',
      });
    }
  }
  if (sizes.length > 1) await page.setViewportSize(original);
}
