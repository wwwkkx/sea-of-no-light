# Sea of No Light · Prompt record

[Watch the result](https://wwwkkx.github.io/sea-of-no-light/) · [Source guide](README.md) · [How the film was made](MAKING.md)

AresW directed this project in Chinese over many iterations. The starting point was an existing WebGL particle experiment and a written brief for a Unity Solar System explorer. The film grew out of that work.

Below are **27 verbatim excerpts** from the user’s brief and follow-up messages, in conversation order. Each English paragraph is a translation prepared for this release. The Chinese quotation immediately below it is the source. Some excerpts are portions of the same message. We preserved spelling, punctuation and changes of direction. The first thirteen excerpts also match the project’s archived prompt record.

This is a selection, not a complete chat export. We omitted local paths, account and installation messages, working-time discussions, production logistics, attachments and portions that do not describe the work shown here. Numbering, headings and the notes below are editorial.

## 01 · A Solar System explorer

**01** · You have eight hours. Limit the scope to the Solar System and finish this task.

> 给你8个小时时间，范围为太阳系，把这个任务完成了

**02** · Design one continuous altitude and scale controller with a floating origin to eliminate coordinate jitter over large distances. Allow seamless travel in both directions between deep space, atmosphere and ground without black screens, loading bars or abrupt fades.

> 必须设计统一的\*\*连续海拔/尺度状态机（Continuous Scale & Altitude Controller）\*\*与\*\*浮动原点系统（Floating Origin）\*\*，彻底消除大尺度空间下的浮点坐标抖动，并实现\*\*无黑屏、无加载条、无生硬淡入淡出\*\*的双向无缝穿越（深空 ⇄ 大气层 ⇄ 地表）：

**03** · Bring in physical atmospheric scattering. Use HDRP Physically Based Sky or a custom Rayleigh and Mie scattering shader. Vary the atmospheric limb, sky gradient and solar halo continuously with altitude.

> \*\*物理大气散射接管\*\*：基于 HDRP Physically Based Sky 或定制 Rayleigh / Mie 瑞利-米氏散射着色器，随高度连续增强大气边缘散射光晕（Limb Scattering）、天空渐变色与太阳光晕。

## 02 · Feedback from the controls

**04** · When I drag a place on the planet into view and scroll down, I want to descend to that place, instead of always entering at the same location.

> 我想要的是我拖动星球到哪里，往下滑下面就是哪里，而不是每次往下滑都是进入一个地方

**05** · Use observations wherever they exist and fit a theoretical model where they don’t. Keep memory use down while preserving realism. Pay attention to the atmosphere as seen by someone looking up from the surface.

> 有观察数据的用观测数据作，没有的就用理论拟合，不要做的内存太大了，但是要真实，同时注意大气的拟合，就是从星球表面看天空的那个视角

**06** · Build the Kuiper belt, some meteoroids and asteroids. Remove all the drawn orbits.

> 把柯伊伯带和一些陨石还有小行星做出来，所有轨道都不要画出来了

## 03 · From an explorer to a film

**07** · Start with the rocket launch, pass through the atmosphere, use Jupiter and Uranus for gravity assists, then take the crewed spacecraft through the Kuiper belt and into a wormhole. Finally it discovers Gargantua. Never show anyone on camera.

> 要从火箭发射，然后过大气层，然后用木星天王星这些做引力弹弓，载人卫星穿过柯伊伯带，进入虫洞，然后最终发现卡放图亚，全程不要出现带人的镜头

**08** · Include a long shot from outside the tiny spacecraft as it passes a vast planet all alone. I also want our own original shot of the passage through the Kuiper belt.

> 其中要有一个长长的镜头，就是在宇宙第三视角拍着小小的卫星孤独的在一个巨大的行星旁边掠过的镜头，然后还要有我们的独创镜头就是穿越柯伊伯带的镜头

**09** · Call the rocket company AresW. Put that name on the launch site and on the rocket.

> 对了，火箭公司就叫AresW,发射场和火箭上都有要这个名字

**10** · Give the spacecraft a more cinematic paint scheme. Make it black and improve the AresW lettering.

> 卫星的涂装搞得帅一点，要符合电影美感，弄成黑色的吧，然后aresw的文字涂装也搞得帅一点

## 04 · The first cut and its problems

**11** · The launch site and the model look too much like toys. They lack detail and the materials don’t have the quality I’d expect in a film.

> 这个发射基地和这个模型都太像玩具，精细度不够，材质打的也一点都不高级，完全不像是电影

**12** · When filming, make the rocket actually fly the route. Include the physical effects. For example, would any components vibrate on entering the wormhole?

> 还有注意就是这个拍摄影片的时候，这个火箭是真正的飞了一遍，各种物理特性都要有，包括进虫洞某些部件会不会有抖动？

**13** · Otherwise it looks as though the rocket is standing still while the background moves. It feels fake.

> 要不然你拍出来感觉就是火箭不动背景在动，太假了

**14** · The whole piece should play like a film. Don’t use sped-up or fast-forward shots. They look artificial.

> 全片就要像电影一般，不能有任何加速快进的镜头，会显得非常假

**15** · For the smoke and vapour, especially the huge cloud of steam at launch, calculate and render it instead of using a flat texture.

> 烟气水汽尤其是发射时产生的大量水蒸气不要做贴图，要真的算出来渲染出来

**16** · I want to see what happens when it disappears at the black hole’s horizon. Would it really escape being torn apart and crushed on the way in? Check the research and follow what it says.

> 消失在黑洞视界，我希望你能够做出来效果，它进去真的不会被拉碎和压扁吗，你查阅资料之后按照资料来

## 05 · Story, materials and the camera

**17** · Set it in 2099. Earth’s resources are so depleted that humanity can barely survive here.

> 大概就是在2099年，地球的资源已经严重枯竭，人类几乎无法在地球上生存下去

**18** · Open on a beautifully designed computer monitor with a complete interface showing the wormhole coordinates and an encoded optical message.

> 开篇是一个电脑的显示屏，这个电脑的显示屏要做的非常漂亮，然后有完整的一套ui，然后显示屏里是虫洞的坐标和一段加密的光信息

**19** · Add a shot after launch, looking back at Earth through the crew cabin window.

> 我希望加一个镜头，就是火箭飞上天了，从乘员舱透过舷窗看向地球的镜头

**20** · Age each component according to its material. Put the wear on the model itself so it stays consistent.

> 但是做旧你要按照每个部件的不同材料属性来做，而且还必须是真实在模型上做出来的，要保证一致性吗

**21** · Render all the opening interiors again in native 4K. Don’t upscale them. Remove as much of the CG look as possible.

> 前面那些内景全部用原生4K重新渲染，不要放大，尽可能消除这种CG感。

**22** · Pay attention to the shoulder joint of the suit, the desk phone, the work headset and the materials, rendering and details of the control room.

> 注意宇航服肩膀衔接的地方，还有那个电话座机和工作耳机，已经整个操作室的材质和渲染还有细节

## 06 · Two editions and an interactive release

**23** · Add Chinese and English subtitles, title the short Sea of No Light, make the opening and end titles, and credit AresW.

> 加上中英文双语字幕，用Sea of No Light 作为短片名，把开头和结尾都做出来，作者就写AresW

**24** · Keep A FILM BY. Remove the Chinese word for author.

> A FILM BY留下，作者中文不要

**25** · Make a new version with English subtitles only. Remove the 2027 New Year greeting. At the end, list the tools and companies we used, such as GPT and NVIDIA, in the style of film credits.

> 把影片重做一个版本，这个版本只要英文字幕，然后把最后的祝贺2027新年文字去掉，在最后把我们用到的东西公司全部列出来，比如gpt,英伟达之类的就像电影一样

**26** · When the film is ready, finish our interactive competition website, upload the entry materials to an open-source GitHub repository and prepare the prompts and English submission materials. The site should feel premium and cinematic. Publish it when ready.

> 这个影片做完，完善我们本来的参赛交互网站、上传参赛内容到GitHub开源仓库、提示词还有英文参赛材料都准备好，网站一定要做得特别高级，有电影质感，做完就可以发布

**27** · Focus on what we modelled and simulated, and disclose the prompts honestly.

> 主要写我们建模和仿真了什么，prompt要如实纰漏出来

## What changed along the way

- The continuous approach was a requirement for the explorer. The film cuts between mission times. It uses slow motion for selected mechanical and close-pass shots.
- The request for a single flight led to several linked calculations. Launch, patched-conic encounters, the fictional passage and the final optical solution have different clocks and assumptions. Camera placement and editing are artistic decisions.
- The last ship receiving its own call is a story device developed during the production. AresW referred to *Interstellar* for tone, scale and camera language.
- A bilingual edition preceded this cut. Only English captions appear in the international edition. The in-world consoles, terminal displays and livery are part of the rendered scenes.

## What the AI did

AresW set the story, requested changes after reviewing the footage, supplied sound material and made the release decisions. OpenAI Codex helped with implementation, procedural modelling, shaders, simulation, validation, editing, the website, translation and documentation. Early development records identify `gpt-6.3-astra` as the lead configuration. Later work used Codex across additional sessions. We cannot verify the exact model variant for every pass.

The rendered film, manual direction, observations, third-party tools and original code have different origins. See [credits and data](CREDITS.md) and [the reproduction guide](MAKING.md) for the scope of the release.
