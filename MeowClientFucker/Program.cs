using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MeowClientFucker;

internal class Program
{
	private struct SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX
	{
		public nint Object;

		public nint UniqueProcessId;

		public nint HandleValue;

		public uint GrantedAccess;

		public ushort CreatorBackTraceIndex;

		public ushort ObjectTypeIndex;

		public uint HandleAttributes;

		public uint Reserved;
	}

	private struct UNICODE_STRING
	{
		public ushort Length;

		public ushort MaximumLength;

		public nint Buffer;
	}

	[StructLayout((LayoutKind)0, CharSet = CharSet.Unicode)]
	private struct DNS_CACHE_ENTRY
	{
		public nint pNext;

		[MarshalAs(UnmanagedType.LPWStr)]
		public string pszName;

		public ushort wType;

		public ushort wDataLength;

		public int dwFlags;
	}

	private struct MBI
	{
		public nint BaseAddress;

		public nint AllocationBase;

		public uint AllocationProtect;

		public nint RegionSize;

		public uint State;

		public uint Protect;

		public uint Type;
	}

	private class AhoCorasick
	{
		private class Node
		{
			public int[] Ch = new int[256];

			public int Fail;

			public List<int> PatternIds = new List<int>();

			public Node()
			{
				Array.Fill(Ch, -1);
			}
		}

		private readonly List<Node> _nodes = new List<Node>();

		public AhoCorasick()
		{
			_nodes.Add(new Node());
		}

		public void Add(byte[] P_0, int P_1)
		{
			int num = 0;
			foreach (byte b in P_0)
			{
				if (_nodes[num].Ch[b] == -1)
				{
					_nodes[num].Ch[b] = _nodes.Count;
					_nodes.Add(new Node());
				}
				num = _nodes[num].Ch[b];
			}
			_nodes[num].PatternIds.Add(P_1);
		}

		public void Build()
		{
			Queue<int> queue = new Queue<int>();
			for (int i = 0; i < 256; i++)
			{
				int num = _nodes[0].Ch[i];
				if (num == -1)
				{
					_nodes[0].Ch[i] = 0;
					continue;
				}
				_nodes[num].Fail = 0;
				queue.Enqueue(num);
			}
			while (queue.Count > 0)
			{
				int num2 = queue.Dequeue();
				for (int j = 0; j < 256; j++)
				{
					int num3 = _nodes[num2].Ch[j];
					if (num3 == -1)
					{
						_nodes[num2].Ch[j] = _nodes[_nodes[num2].Fail].Ch[j];
						continue;
					}
					_nodes[num3].Fail = _nodes[_nodes[num2].Fail].Ch[j];
					queue.Enqueue(num3);
				}
			}
		}

		public List<(int patId, int endPos)> Search(byte[] P_0, int P_1)
		{
			List<(int, int)> list = new List<(int, int)>();
			int num = 0;
			for (int i = 0; i < P_1; i++)
			{
				num = _nodes[num].Ch[P_0[i]];
				for (int num2 = num; num2 != 0; num2 = _nodes[num2].Fail)
				{
					List<int> patternIds = _nodes[num2].PatternIds;
					for (int j = 0; j < patternIds.Count; j++)
					{
						list.Add((patternIds[j], i));
					}
				}
			}
			return list;
		}
	}

	private static int _pbLine = -1;

	private static bool _pbDone = false;

	private static string _logContextBlobCache = null;

	private static bool _logContextLoaded = false;

	private static string _logContextPathUsed = null;

	private static readonly string[] VanillaPackages = new string[22]
	{
		"net.minecraft.", "com.mojang.", "javax.", "java.", "org.objectweb.", "com.google.", "org.apache.", "io.netty.", "org.luaj.", "javassist.",
		"org.apache.logging.", "org.apache.commons.", "sun.", "jdk.", "oracle.", "com.sun.", "org.lwjgl.", "org.slf4j.", "org.apache.maven.", "org.fusesource.",
		"org.eclipse.", "org.codehaus."
	};

	private static readonly ClientDef[] Clients = new ClientDef[363]
	{
		new ClientDef
		{
			Name = "Novoware Client",
			Color = ConsoleColor.DarkMagenta,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "auth.nuvow@re" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Vape Client",
			Color = ConsoleColor.Blue,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[3] { "d1.vape.gg", "vape.gg", "www.vape.gg" }
		},
		new ClientDef
		{
			Name = "Pika Client",
			Color = ConsoleColor.Red,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[1] { "pikainjection.xyz" }
		},
		new ClientDef
		{
			Name = "198Macros Client",
			Color = ConsoleColor.Yellow,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[2] { "api.198macros.com", "198macros.com" }
		},
		new ClientDef
		{
			Name = "Prestige Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Both,
			JavawStrings = new string[6] { "dev.zprestige", "dev/zprestige", "zprestige", "Prestige-refmap.jsonPK", "prestige.mixins.jsonPK", "dev/zprestige/prestige/api/mixin/K.class" },
			DnsStrings = new string[2] { "api.prestigeclient.vip", "prestigeclient.vip" }
		},
		new ClientDef
		{
			Name = "Onyx Client",
			Color = ConsoleColor.DarkGray,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[2] { "net/onyx/", "net.onyx." },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Orchard Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[4] { "client-orchard.refmap.jsonPK", "dev/orchard/orchard/aaaaaea.classPK", "dev/orchard/orchard/api/aaaaacc.classPK", "dev/orchard/orchard/api/aaaaado.classPK" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Krypton Client",
			Color = ConsoleColor.Green,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[3] { "dev/krypton/", "dev.krypton.", "skid/krypton" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Argon Client",
			Color = ConsoleColor.Magenta,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[6] { "dev/lvstrng/argon/", "lvstrng/argon", "dev/lvstrng/argon/PK", "dev/lvstrng/argon/Argon.classPK", "dev/lvstrng/argon/Main.classPK", "dev/lvstrng/argon/event/PK" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Boze Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[5] { "dev/boze/loader/KnotEntryPoint.class", "dev/boze/loader/KnotEntryPoint.classPK", "dev/boze/loader/KnotEntryPoint", "libboze.so", "libboze.dylib" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Dqrkis Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Undetectable Trident Fly. Requires Rain, RipTide" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "06dWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.elementars.eclient.command.commands.AntiVoidCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "3arthh4ck Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.earthhack.impl.commands.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "5C Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fifthcolumn.n.modules.AntiAim" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "22qq Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[3] { "com/ishland/vmp/ui/settings/SliderSetting", "dev/kir/cubeswithoutborders/client/mixin/EndCrystalItemMixin.class", "dev/kir/cubeswithoutborders/client/mixin/ClientPlayerEntityMixin.class" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Abstract",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.wms.abstractclient.mixin.mixins.MixinRenderEnderCrystal" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Achilles Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.src.main.template.rip.api.event.events.EntityHealthEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Agalar Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.mrhakan.agalarhack.Main" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "AimWhere Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "1.8.9-Forge.src.main.me.kiras.aimwhere.modules.combat.TPAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Alien Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.luminous.api.events.impl.EntityVelocityUpdateEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "AllahWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "allah.owns.me.allahware.guiscreen.hud.ArmorDurabilityWarner" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ananta Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ritomg.ananta.module.modules.combat.AutoXp" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Andy Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "DTool.command.impl.ArmorStand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ape Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.obamabob.apeclient.clickgui.windows.AuraSettings" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Apollo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.apollo.api.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ares Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "ares-fabric-1.16.src.main.dev.tigr.ares.fabric.event.player.AntiHitboxEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Arsenic Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "arsenic.injection.accessor.IMixinS12PacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Arsenic2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "blebdapleb.arsenic.arsenic.event.events.EventReach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Artemis Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "artemis.mods.Combat.Antibot" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Astera,Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.lyrica.commands.impl.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Asteria.rip Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "1.19.4.src.main.net.caffeinemc.phosphor.api.util.CrystalUtils" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Astralis Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "java.astralis.mixin.accessor.network.EntityVelocityUpdateS2CPacketAccessor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Astro.dev Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "international.astro.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Atlas Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "best.reich.ingros.commands.MacrosCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Atomic Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zeroX150.atomic.feature.command.impl.ForEach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Atrium Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me._3000IQPlay.atrium.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BBCWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bbcdevelopment.addon.bbcaddon.modules.combat.AntiBed" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Backdoored Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.backdoored.hacks.client.LogoutSpots" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Bape Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "mc.bape.module.blatant.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BeefSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.gamesense.api.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BerryBobus Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.phobos.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BetaX Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.niuren.events.event.TotemEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BigG Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.bigg.module.assist.NetWorkAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BigRat Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bleach.hack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BlackAndWhite Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ghosttypes.reaper.modules.chat.ArmorAlert" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BladeCore Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.bladecore.mixin.accessor.network.AccessorSPacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BleachHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.bleachhack.event.events.EventReach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Blessed Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "main.zov.blessed.crack.by.laqwrt.imagesBytes.CombatGuiImageBytes" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BloomWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.offeex.bloomware.mixin.particle.MixinTotemParticle" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BossWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bossware.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "BoyKisser Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.lambda.mixin.accessor.network.AccessorSPacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Bubby Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bubby.client.irc.pircBot.NickAlreadyInUseException" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Byte Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.syuto.bytes.module.impl.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Byte Utility Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.me.danny125.byteutilitymod.modules.combat.AntiBots" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "C.U.M Fusion Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.cum.fusion.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CX Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "minecraft.de.chrissx.mods.building.FastBreak" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Caizm Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cn.trollaura.mixin.IMinecraft" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cake Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "minecraft.CakeClient.modules.combat.AutoWtap" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Calypso Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.gavin.calypso.events.ArmorVisibilityEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Candy Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fc.client.candy.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CarrotHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.hero.onepop.mixins.OnePopMixinLayerArmorBase" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Catmi Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.catmi.command.commands.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Catmi Rewrite Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.catmi.command.commands.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CatsWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cats.gg.CatsWare.modules.Move.NoSlow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ChucKHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.chuck.chuckhack.events.block.GetBlockReachDistanceEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Claudius Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.crimp.claudius.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Click Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.noat.click.Clicker" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ClickCrystals Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.github.itzispyder.clickcrystals.ClickCrystals" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Coffee Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "coffee.client.feature.command.impl.ForEach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cookie Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.bebeli555.cookieclient.events.block.GetBlockReachDistanceEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cosmos Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cope.cosmos.asm.mixins.accessor.ISPacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CousinWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.ace.nordclient.command.commands.Spotify" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cr33pyWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.fxcte.creepyware.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cranberry Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "nl.snoworange.cranberry.features.module.modules.combat.AutoAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CrossSince Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.features.module.modules.combat.HitBox" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Crystal Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "minegame159.minegame159.meteorclient.events.entity.player.JumpVelocityMultiplierEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cue Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cn.origin.cube.event.events.player.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CurryMod Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.logging4j.currymod.mixin.ArmorFeatureRendererMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cursa Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.spartanb312.cursa.hud.huds.CombatInfo" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Curse Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.curseclient.client.extension.webhook.Webhook" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Cute Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "sb.love.hud.components.ArmorWarningComponent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "CwHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.cwhack.CrystalDataTracker" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Doomsday Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[3] { "8rK;Zq&e\\ >i?eY", "9+]0dtEHe1", "2ElA5U#T'e'" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Dent Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.dent.client.module.modules.combat.Revenge" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "DestroySquad Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.cmd.impl.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Devu Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.devu.features.module.modules.combat.Criticals" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Doki Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "just.monika.IQ救不了主播你因为你反编译我端子.DokiDokiLegitClient" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "DotGod.cc Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.pignol.swift.api.mixins.MixinLayerArmorBase" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "DrugHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "ru.drughack.api.event.impl.EventFireworkVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Echo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[2] { "hack/echo/gg", "hack/echo/fG" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Elementars.com Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fail.mercury.client.client.modules.combat.AntiChainPop" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Elysian Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.elysian.client.module.modules.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Epsilon Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Client.src.main.club.eridani.epsilon.client.mixin.mixins.accessor.entity.AccessorEntityTippedArrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Epsilon+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "studio.coni.epsilon.mixin.mixins.accessor.entity.AccessorEntityTippedArrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Europa Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.europa.api.manager.event.impl.world.EventCrystalAttack" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Evangelion Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.evangelion.client.elements.ElementArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "EvliEye Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "gg.evlieye.commands.PotionCmd" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Evo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cf.warriorcrystal.evo.BitcoinMiner" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ExosWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "ru.levin.events.impl.move.EventNoSlow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FDP Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.forge.mixins.block.MixinBlockAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FabricHax Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.github.pranavgade20.fabrichax.automationhax.Scaffold" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FamilyFunPack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "family_fun_pack.commands.BlockAtCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FencingF+2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.fenci.fencingfplus2.events.player.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ferox Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.olliem5.ferox.api.util.module.CrystalPosition" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Fira Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.cout970.fira.coremod.mixin.MixinRenderEnderCrystal" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Fire Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "build.sources.main.dev.zprestige.fire.event.impl.RenderCrystalEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FireWork Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Firework-Client.src.main.com.firework.client.Features.CommandsSystem.Commands.WebhookCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FiveGuys Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.dev.fiveguys.module.combat.FastBow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Flawless Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.flawless.api.events.impl.TotemEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Floppa Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.brownzombie.floppa.event.events.EventRenderArmorLayer" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Fog Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.fogclient.entity.EntityPvPBot" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Forever Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "we.devs.forever.api.event.events.player.ReachEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ForgeHax Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.fiki.forgehax.api.spam.SpamTrigger" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Francium Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.gopro336.zenith.event.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Freemanatee Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zopac.freemanatee.event.KamiEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FrogWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fail.mercury.client.client.modules.combat.AntiChainPop" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FrostBurn Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.evaan.frostburn.module.modules.combat.AutoAnchor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "FutureX Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Method.Client.module.Onscreen.Display.Armor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Galactie Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.maxmods.learnfabric.features.module.impl.Categories.Combat" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GameSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.gamesense.api.event.events.ReachDistanceEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Gardenia Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.kambing.gardenia.Agent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Garuff Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.garume.Garuff.event.events.event.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Gate Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.thef1xer.gateclient.modules.combat.AutoTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GateClient 1.19.2",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.thef1xer.gateclient.modules.combat.TpReach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GeraldHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.gerald.hack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GhostBleach Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.lambdaurora.lambdynlights.event.events.EventReach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GishCode Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "i.gishreloaded.gishcode.hack.hacks.AimBot" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Gladiator Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "club.megyn.megyndotclub.modules.AnvilAuraModule" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Glass Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.forge.mixins.block.MixinBlockAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Glow Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.client.glowclient.mods.AntiPotion" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GrassWare.win Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zane.grassware.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "GumTune Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "rosegold.gumtuneclient.config.pages.GemstoneMacroAOTVRoutes" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Hanabi Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "life.hanabi.event.events.impl.player.EventNoSlow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "HayBale Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.luxtix.haybale.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "HemHacks Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.grilledham.hamhacks.mixin.MixinEntityVelocityUpdateS2CPacket" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Hiassi.su Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.hollow.sputnik.api.mixin.mixins.render.MixinLayerBipedArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "HitlerHax Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "mod.hitlerhax.event.events.HtlrEventTotemPop" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "HockeyWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.hockey.hockeyware.client.events.player.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Huzuni Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.halalaboos.huzuni.gui.widgets.ArmorStatusWidget" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Huzuni+2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cf.warriorcrystal.other.Colours" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "HydraWare+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "club.auth.hydraware.module.modules.combat.Anchor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Hydrogen Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.thealtening.auth.AltService" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Hypnotic Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.hypnotic.mixin.ChunkAccessor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ikea Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.vined.ikea.utils.DiscordWebhook" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Incoming Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "build.sources.main.me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Infinity2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.github.frontear.infinity.mixins.tweaks.autoclicker.MinecraftMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "InfinityLoop Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.jhlabs.image.KaleidoscopeFilter" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "InvincibilityHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.invincibilityhack.mixin.HealthUpdateS2CPacketMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Jackey Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "sources.codes.som.anthony.koffee.BlockAssembly" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Jex Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.dustin.jex.event.misc.EventEntityHitbox" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "JigokuSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "botnet.auth.jigokusense.module.modules.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Jobless Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.dov.jobless.client.managers.spotify.Song" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "JorgitoHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ijese.jorgitohack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Juice Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "clientname.extras.WebhookSender" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "KAMI Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zeroeightsix.kami.feature.module.Module" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kami++ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "ssl.wastaken.kamipp.DiscordPresence" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kami5 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "tech.mmmax.kami.api.binds.IBindable" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kamiblue Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.kamiblue.client.mixin.MixinLoaderForge" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kana Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cypphi.kana.EventHandler" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kappa Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.slmpc.kappaclient.asm.mixin.ClientConnectionMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "KettleHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cn.origin.cube.module.modules.combat.KillAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kevin Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "minecraft.kevin.module.modules.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kiwi Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.tangykiwi.kiwiclient.gui.hudeditor.components.ArmorComponent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Koks Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.thealtening.api.TheAltening" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Konas Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "build.sources.main.me.darki.konas.command.commands.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Korppu Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.dev.mlml.korppu.module.modules.AntiAim" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kura Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.windyteam.kura.command.commands.web.YoutubeDownload" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Kura NextGen Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.dyzjct.kura.mixin.block.MixinBlockWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LBounce Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.features.module.modules.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lambda Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.lambda.mixin.render.ArmorFeatureRendererMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lantern Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.features.module.modules.player.AntiVoid" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LavaHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "server.src.main.the.kis.devs.server.websockets.AbstractWebSocket" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Leave Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.leave.old.Utils.NoSlowDownUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Legacy Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.dev.legacy.api.event.events.misc.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LeuxBackdoor Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.accessmodifier364.leuxbackdoor.client.event.events.EventRenderArmorOverlay" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiquidBounce Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.mixins.lithium.MixinChunkAwareBlockCollisionSweeperBlockPos" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiquidBounce+ Reborn Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.forge.mixins.block.MixinBlockAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiquidCat Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.forge.mixins.block.MixinBlockAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiquidShadow Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.features.module.modules.combat.AntiFireBall" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiquidX Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.features.module.modules.combat.NoClickDelay" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ListedHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.listed.listedhack.client.event.events.EventGetBlockReachDistance" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LiveSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "livesense.livesense.module.modules.CrystalTriggerBot" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LmaoBox Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "lmaobox.holyfuckthisismodulesfolder.categories.category.AntiBedAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lover Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.blackhig.zhebushigudu.lover.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lucky Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "just.monika.LiteraruteMC.Lucky.config.ConfigManager" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "LumaHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.api.util.BurrowUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lumina Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.stormcph.lumina.module.impl.category_mng.impl.CombatCata" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Lynx Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.based.lynx.module.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MCP Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.dev.wrrulosdev.mcpclient.client.commands.cmd.AuthMeVelocityExploitCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MacHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "mac.hack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MackMod Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.hause.mackmod.module.modules.combat.Criticals" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Marlow Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.mommymarlow.marlowclient.module.impl.combat.AutoAnchor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "McDonald Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.perry.mcdonalds.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MedusaWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "medusa.ware.module.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Medved Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.me.ghluka.medved.mixin.ExampleMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MelodySky Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "java.xyz.Melody.ClientLib.SkyblockArea" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Melon Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.zenhao.melon.mixin.block.MixinBlockWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MelonHack+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "jibet.zenhao.melon.mixin.client.MixinBlockWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Mercury Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fail.mercury.client.client.modules.combat.AntiChainPop" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Meteor Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "meteordevelopment.meteorclient.commands.arguments.MacroArgumentType" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Meteor+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "nekiplay.meteorplus.features.modules.combat.AntiBotPlus" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "MetteroV2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "meteordevelopment.meteorclient.events.entity.player.CobwebEntityCollisionEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Mint Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "mint.events.CrystalAttackEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Mint2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.melbourne.commands.impl.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Mirai Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.Mirai.impl.module.combat.AutoLog" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Misericordia Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "halq.misericordia.fun.executor.modules.combat.AutoWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Moloch.su Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.afterdarkness.moloch.event.events.render.RenderBossHealthEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Momentum Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.linus.momentum.gui.hud.element.AnchorPoint" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Monke Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "monke.modules.combat.Aimbot" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Moonlight (Meadows) Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.kawaiizenbo.moonlight.Config" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Moonlight3 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.moonlight.event.events.CrystalAttackEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Mousse Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.snoworange.mousse.event.listeners.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Myau Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "myau.mixin.MixinBlockWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NClient Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.ngames.nclient.hack.hacks.AdvClickerDelays" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Nami Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "nami-api.src.main.namidevelopment.kiriyaga.api.core.TotemCounterService" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NanoSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.supermic.nanosense.mixins.accessor.entity.AccessorEntityTippedArrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Neko+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.vaimok.nekoplus.api.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Neptunium Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.corruptionhades.vapemenu.module.impl.combat.Criticals" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Nicotine Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.nicotine.events.RenderArmorEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NightX Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.aspw.client.features.module.impl.movement.speeds.velocity.Velocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NineHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ninethousand.ninehack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Noat Wurst+2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.travis.wurstplus.wurstplustwo.guiscreen.hud.WurstplusArmorDurabilityWarner" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NobleSix Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.noblesix.hl32k.HL32K" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NoobHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.awsomemanpop1.noobhack.module.modules.combat.KillAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Norules Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Norules.com.viaversion.viabackwards.VelocityPlugin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Notorious Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.gavin.notorious.hack.hacks.chat.PotionAlert" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NullPoint Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.nullpoint.api.events.impl.TotemEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "NutGod.CC Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zeroeightsix.kami.KamiMod" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Oak Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.leeeaf.oakclient.event.events.TotemUsedEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "OmegaHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "OmegaHack Rewrite Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "keystrokesmod.client.module.modules.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "OnePop Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "rina.onepop.club.api.util.world.CrystalUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Onigiri Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.kankantari.onigiriclient.OnigiriClient" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Orion Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ghosttypes.orion.modules.chat.ArmorAlert" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Osiris Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.finz0.osiris.command.commands.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Outrage Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "pw.yallxe.outrage.modules.modules.combat.AutoTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "OyVey Rewrite Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "OyVey+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.muffin.oyveyplus.api.utils.CrystalUtils" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ozark Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.trambled.ozark.mixins.MixinBossHealth" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PGz Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.phobos.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Past Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.olliem5.past.api.util.world.CrystalUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PastiqueV2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.rubberduck.pastique.mixin.ClickableWidgetMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PepsiMod Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.daporkchop.pepsimod.gui.clickgui.window.WindowCombat" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PerryPhobos Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.phobos.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PhoboxNotGay Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.phobos.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PigHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.earth.phobos.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Piston Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.pistonmaster.pistonclient.gui.modules.combat.AutoTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Pocket Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "gateway.EaglercraftXBungee.src.main.net.lax1dude.eaglercraft.v1_8.plugin.gateway_bungeecord.server.HttpWebSocketHandler" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PollosHook Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.pollos.polloshook.api.command.args.MacroArgument" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Postman++ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.srgantmoomoo.mixin.mixins.MixinBlockWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "PubDLC Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "xyz.pub.api.events.impl.EventPopTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Qubit Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "org.quantumclient.qubit.mixin.MixinEntityVelocityUpdateS2CPacket" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Raion Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.robeart.raion.client.events.events.entity.AddEntityVelocityEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Raven B++ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "keystrokesmod.client.module.modules.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "RavenWeave Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.pianopenguin471.mixins.IS12PacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Razmorozka Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.amfero.razmorozka.Discord" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Realth Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.hollow.sputnik.api.mixin.mixins.render.MixinLayerBipedArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Reaper Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.ghosttypes.reaper.modules.chat.ArmorAlert" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Rebirth Alpha Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "build.tmp.expandedArchives.forge-1.12.2-14.23.5.2860-inject_src.jar_9dc3fbaa5ca7b66255ea5693cd3b5294.net.minecraft.advancements.critereon.package-info" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Rebirth Nextgen Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.rebirthclient.api.events.impl.TotemEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Reflection Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "xside.reflection.modules.movement.AntiWeb" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "RenoSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.sjnez.renosense.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "RenoSenseTwo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Rat.RAT.com.sun.jna.platform.mac.DiskArbitration" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "RerHack.club Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "club.shrimphack.swag.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Resilience Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.krispdev.resilience.command.commands.CmdKillAuraMode" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Reznya Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "zimnycat.reznya.utils.KillAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Rocan Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.rina.rocan.api.util.crystal.BlockUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "RoseGold Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "rosegoldclient.commands.ChangeVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ruby Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.zprestige.ruby.manager.TotemPopManager" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Ruhama Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bleach.a32k.MapPeek" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SHGR Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.kamiskidder.shgr.SHGR" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SMPHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.fabricmc.smphack.Hacks.AimBot.AutoAim" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SafePoint+2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "safepoint.two.core.event.events.CrystalAttackEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SafePoint.club Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "thefellas.safepoint.impl.modules.combat.AC_KillAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Satellite Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.github.satellite.features.module.combat.AntiCrystal" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Selene Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "mod.selene.api.utils.TotemPopChams" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Seppuku Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.rigamortis.seppuku.api.event.gui.EventRenderPotions" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SerenityCE Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "host.serenity.serenity.modules.combat.AntiKnockback" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SexHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.noat.sexhack.client.guiscreen.hud.WurstplusArmorDurabilityWarner" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ShafferHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "ShafferHackSRC.build.sources.main.me.HHA.shafferhack.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ShellSock Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.netease.mc.modSS.mod.mods.COMBAT.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Shoreline NEW Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.shoreline.client.api.config.MacroConfig" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ShrimpHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "aids.dev.shrimphack.auth.WebhookInformer" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Silence Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Silk Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cc.silk.module.modules.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SkidBounce Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.ccbluex.liquidbounce.injection.forge.mixins.block.MixinBlockAnvil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Skidd.ed Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "main.skiddedclient.mixins.ChunkAccessor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Skilled Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.vene.skilled.modules.mods.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Slack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cc.slack.features.modules.impl.combat.AntiFireball" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Smok Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "! Smok.src.main.me.sleepyfish.smok.rats.impl.blatant.Aura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sn0w Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.skitttyy.kami.api.binds.IBindable" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sol Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.github.solclient.client.event.impl.HitboxRenderEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sorus Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Core.src.main.org.sorus.client.module.impl.chatmacros.ChatMacros" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "SpiderSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.gamesense.api.event.events.ReachDistanceEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Splash Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "splash-server-master.src.main.server.website.Website" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Stay Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.stay.features.modules.combat.Anti32KTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sudo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "sudo.core.hwid.utils.Webhook" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sumo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.fishermen.fpsdisplay.settings.Killaura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sunshine Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "nl.chromaticvision.sunshine.impl.module.modules.misc.SilentPearl" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sushi Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.sushiclient.client.command.parser.BlockArrayParser" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Swift Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.pignol.swift.api.mixins.MixinLayerArmorBase" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Sydney Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.aidan.sydney.commands.impl.MacroCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Syracuse Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.fabricmc.fabric.event.impl.EndCrystalExplosionMcPlayerEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "System Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dlindustries.vigillant.system.mixin.EndCrystalItemMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "THSense Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.Skid.Jello.Opacity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Tarasande Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "package-mod-fixes.src.main.su.mandora.tarasande_mod_fixes.injection.mixin.baritone.MixinLookBehavior" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "TeddyWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.chompchompdead.teddyware.client.module.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Temple Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "xyz.templecheats.templeclient.event.events.render.ArmorEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Tensor Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.tensor.backend.mixins.ArmorFeatureRendererMixin" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ThunderHack Recode Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "thunder.hack.core.manager.client.MacroManager" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Tokyo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.github.racoondog.tokyo.commands.LookAtCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Tomato Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "events.EventVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Toxic.club Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.endr.toxic.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "TransWare Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "fr.undev.transware.module.combat.Aura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Trinity Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.leon.trinity.events.main.EventGetBlockReachDistance" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Trinity+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.leon.trinityplus.events.main.EventGetBlockReachDistance" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "TrollGod.cc Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.hollow.trollgod.api.mixin.mixins.render.MixinLayerBipedArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Trollhack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.luna5ama.trollhack.mixins.accessor.entity.AccessorEntityTippedArrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "TurcoHack.cc Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "zirve.loves.mans.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Turok Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.oldturok.turok.module.modules.combat.AntiKnockback" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "UZI Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.kix.uzi.api.game.impl.packet.AccessorSPacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "UZI Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "io.fishermen.fpsdisplay.settings.AutoGapple" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Uop.cc Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Urmomia Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.urmomia.events.entity.player.JumpVelocityMultiplierEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Vapid Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.pyr0byte.vapid.modules.ModuleAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Vertex Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "vertex.client.feature.command.impl.ForEach" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "VeteranHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.veteran.hack.command.commands.GenerateWebsiteCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Virgin Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "bre2el.fpsreducer.feature.module.modules.combat.AimAssist" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Vox Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.rabies.vox.modules.modules.AutoClickerModule" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Vrpos Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "vp.client.vrpos.module.combat.CrystalAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "VydraHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.vydra.death.screen.modules.impl.combat.SkullBurrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "W1seHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "build.sources.main.me.wise.w1sehack.api.event.CrystalBlockRenderEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Walksy Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "net.walksy.client.events.client.GetVelocityMultiplierEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "WhiskerZ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.lambda.mixin.accessor.network.AccessorSPacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Winter Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cc.winterclient.client.event.ext.scenarios.EventArrowLoose" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Wiz Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "WizClient.modules.movement.NoSlowdown" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Wurst+1 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.travis.wurstplus.module.modules.combat.Aura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Wurst+2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.travis.wurstplus.wurstplustwo.guiscreen.hud.WurstplusArmorDurabilityWarner" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Wurst+3 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.travis.wurstplusthree.command.commands.BurrowBlockCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Wurst- Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Public Modules W-.OldAutoTotem" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Xdolf Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "minecraft.com.darkcart.xdolf.clickgui.windows.WindowAura" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Xenophyre Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.krymz0n.xenophyre.impl.module.combat.AutoArmor" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Xulu Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "xuluv1.5.2.com.elementars.eclient.command.commands.AntiVoidCommand" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Xulu+ Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.NewTotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ZSpaceHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "dev.zspacehack.gui.ArmorHUD" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zeon Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "crystal.addons.CrystalCL" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ZeroHack Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cum.xiaomao.zerohack.mixins.accessor.entity.AccessorEntityTippedArrow" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "ZeroTwo Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.сс.zerotwo.api.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zinc Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "com.zinc.hack.api.utils.CombatUtil" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zispanos Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.zeroeightsix.kami.feature.module.Module" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zodiac Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "cat.yoink.zodiac.module.modules.combat.AutoCrystal" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zori Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.alpha432.oyvey.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zyklon Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "client.src.respectful.rapist.client.mapping.mappings.S12PacketEntityVelocity" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zenith Macros Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[1] { "zenith-license.fly.dev" }
		},
		new ClientDef
		{
			Name = "reDACTED Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "me.tastybulb.asylum.api.event.events.TotemPopEvent" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Xenon V2 Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "/com/xenon/XenonClient.class" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Karma Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[2] { "karma.rip", "Karma.rip" }
		},
		new ClientDef
		{
			Name = "Velaris Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[1] { "velaris-auth.tvanvinkenroye.workers.dev" }
		},
		new ClientDef
		{
			Name = "anamvmnt Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.DnsCache,
			JavawStrings = Array.Empty<string>(),
			DnsStrings = new string[1] { "anamvmnt" }
		},
		new ClientDef
		{
			Name = "Water Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[2] { "com/water/mixin/AbstractClientPlayerEntityMixin.classPK", "/com/water/WaterClient.class" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Noxx Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[2] { "LICENSE_noxx-clientPK", "assets/noxx-client/PK" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Calcium Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[1] { "Calcium Client utility mod" },
			DnsStrings = Array.Empty<string>()
		},
		new ClientDef
		{
			Name = "Zelith Client",
			Color = ConsoleColor.Cyan,
			StringColor = ConsoleColor.White,
			Mode = ScanMode.Javaw,
			JavawStrings = new string[2] { "zelith-refmap.jsonPK", "com/zelith/mixin/" },
			DnsStrings = Array.Empty<string>()
		}
	};

	private static readonly string[] GenericFlags = new string[621]
	{
		"USN Journal Cleaner", "Delete USN Journal", "Self Destruct", "Generic Selfdestruct", "Saves the last modified date after self destruct", "Anti SS Tool", "String Cleaner", "Possible Destruct", "CwCrystal", "CwCrystalOld",
		"CwCrystal2", "MarlowCrystalReWrite", "AnchorMacroRewrite", "AnchorMacro", "AnchorMacroRe", "AntiAntiCw", "AutoDtap", "AutoDtaps", "Auto Crystal", "Crystal Optimizer",
		"Generic Crystal Optimizer", "Crystal Clicker", "Double Crystal", "Double Anchor", "Anchor Exploder", "Anchor Placer", "MarlowAnchor", "Generic autoanchor", "AutoAnchor", "autoanchor",
		"CwCrystalOld", "HotbarRestock", "Auto Totem", "AutoTotem", "Auto Inv Totem", "AutoInventoryTotem", "Totem Offhand", "InventoryTotemLegit", "Hover Totem", "Auto Hit Crystal",
		"AutoHitCrystal", "Auto Double Hand", "AutoDoubleHand", "AutoDHandReWrite", "Auto Retotem", "Autoretotem", "legit retotem", "Force Totem", "Auto Switch To Totem", "Auto Totem Buy",
		"TriggerBot", "Stray Bypass", "Kill Aura", "CrystalAura", "MaceAura", "Silent Mace", "Mace Aim", "Mace Swap", "Mace Hit", "Aim Assist",
		"Silent Aim", "BowAimbot", "ClickAimassist", "Auto WTap", "AutoWTap", "W Tap", "Shield Disabler", "Auto Shield Breaker", "Generic Shieldbreaker", "No Miss Delay",
		"Auto Hit Crystal", "Static HitBoxes", "Static Hitboxes", "Totem Hit", "Auto Dtap", "AutoDtap", "NoShieldDelay", "Disable Shields", "Generic disable shield", "AntiInvis",
		"Attack invisibles", "Only Crit", "Only Crit Sword", "Only Crit Axe", "Fake Punch", "Damage Tick", "Anti-Weakness", "Ghost Obby", "Fake Ghost", "No Jump Delay",
		"Auto Jump Reset", "NoJumpDelay", "Fast Place", "No Break Delay", "FastBreak", "Fake Lag", "Ping Spoof", "Pack Spoof", "Static HitBoxes", "WebMacro",
		"Elytra Swap", "Elytra Glide", "Elytra Predict", "Auto Firework", "Firework Macro", "Fast Bridge", "BridgeAssist", "Fast Swim", "Auto Sprint", "Auto sneak",
		"No Bounce", "Anti Trap", "InventoryMove", "AutoLootYeeter", "Auto Looter", "AutoLoot", "Chest Stealer", "Auto Pickaxe", "Auto Tool", "Auto Mine",
		"Auto Eat", "Auto Pot", "Auto Pot Refill", "Potion Refill", "Auto XP", "Fast EXP", "Auto Sell", "Shulker Dropper", "Bone Dropper", "Key Pearl",
		"Cord Snapper", "Auto Tpa", "Auto MineCart", "Auto Crafter", "Auto Web", "Auto Spawner Sell", "Auto Restock", "AutoPearlRestock", "HotbarRestock", "Player ESP",
		"Storage ESP", "Block Esp", "Entity ESP", "Kelp ESP", "Trident ESP", "Arrow ESP", "Circle ESP", "Item ESP", "Netherite Finder", "Health Indicators",
		"Target HUD", "Rtp Base Finder", "RTP End Base Finder", "Tunnel Base Finder", "Auto Clicker", "Autoclicker", "Click Simulation", "Crystal Clicker", "Auto Hit Crystal", "Walksy Optimizer",
		"Crystal Optimizer", "blatant mode", "Donut SMP Bypass", "Fakeplayer", "Fake Lag", "AutoHeadBob", "Auto HeadBob", "AutoAgro", "AutoLootYeeter", "Kill Aura",
		"Auto Armor", "Autoarmor", "Bed Macro", "Quick Macro", "Trap Save", "Anti Bot", "Pack Spoof", "Ping Spoof", "AutoLootYeeter", "Auto Loot",
		"Cord Snapper", "Key Pearl", "Elytra Swap", "Mace Swap", "Auto Tool", "Auto Mine", "Bone Dropper", "Auto Sell", "Shulker Dropper", "Anti Trap",
		"Replace Mod", "Bypasses stray's Anti-TriggerBot", "Stops while Auto Crystal is running", "Helps you do the air place/double anchor", "Checks if the player is blocking your hits with a shield", "Target hud will disappear after 10 seconds", "Key to add/remove friends", "Key that starts double anchoring", "Key to activate the chest stealer", "Key to enabled the module",
		"Settings for the client", "For servers with freeze plugins that don't let you open the GUI", "Enables LGBTQ mode", "Doesn't let you hit friends", "Disables aim assist for friends", "Tells you if you're aiming at a friend or not", "Automatically aims at players for you", "Aims at the last attacked player", "Stop at Target Vert", "Stop at Target Horiz",
		"Precision of the target position", "Automatically blows up respawn anchors for you", "Switch Chance", "Glowstone Delay", "Glowstone Chance", "Explode Chance", "Only Charge", "Automatically crystals fast for you", "Times your crystals for a perfect d-tap", "Predict Damage",
		"Predict Crystals", "Automatically hit-crystals for you", "Automatically opens and closes the inventory for you", "Automatically throws health potions when low on health", "Refills your hotbar with potions", "Makes your crystals disappear faster client-side so you can place crystals faster", "Equips a totem in your totem and offhand slots if a totem is hovered", "Switches to your totem slot and offhands a totem if you dont have one already", "Automatically hits players for you", "Will hit the player no matter if you're eating or blocking with a shield",
		"Automatically clicks for you", "Automatically throws XP bottles for you", "Lets you move freely around the world without actually moving", "Holds back packets making the server think your internet connection is bad.", "Prevents you from certain actions", "Renders players through walls", "Renders storage blocks through walls", "Donut Bypass", "Auto-aims at nearest player below you when flying with elytra and holding a mace.", "Only aim when using elytra",
		"Only When Flying", "Only With Mace", "Only aim when holding a mace", "Mace Hit", "Switches to a mace when attacking.", "Walksy Optimizer but more customizable", "Simulates actual mouse clicks when placing crystals", "Requires two keys to be pressed simultaneously to open GUI", "Anti Aliasing | This can impact performance if you're using tracers but gives them a smoother look |", "Expands a player's hitbox.",
		"Module that helps you escape Polish traps", "Automatically drops bones from spawner", "Drop delay", "Goes to shop buys shulkers and drops automatically", "It detects whenever the hungerbar/health falls a certain threshold, selects food in your hotbar, and starts eating.", "Switches to a firework and uses it when you press a bind.", "Module that allows players to automatically mine", "Module that automatically switches to best tool", "Automatically starts flying when right-clicking firework rocket while standing still", "Spams use action.",
		"Move freely with smooth camera", "Switches to an ender pearl and throws it when you press a bind", "Boosts you when using riptide with a trident.", "Out of water", "Highlights selected blocks through walls", "Highlights kelp that reaches the water surface for base finding", "Draws a line from your player to the other", "Draws a line from your player to the storage block", "Highlights drowned with tridents", "This module makes it so you can't do certain stuff if you have a player friended!",
		"legit retotem", "Puts a totem in your hotbar as well, if enabled (Setting below will work if this is enabled)", "When you get close to a player your aim sticks to the player.", "Aim at head", "Automatically clicks.", "Left Click Delay", "Right Click Delay", "Performs critical attacks when you hit your target.", "Only KillAura", "Only performs crits when using killaura.",
		"Only attacks an entity when a specified weapon is in your hand.", "Prevents you from being moved by external forces.", "Allows movement while inventory is open", "Allows you to hit the player from a distance", "BridgeAssist", "Automatically shifts on edge of block when you hold block in hand.", "Fly faster while using Elytra.", "Swim faster in water", "Allows you to fly", "Automatically places web.",
		"Seamlessly swap between an Elytra and a Chestplate with a configurable keybinding", "If elytra is not in hotbar it will move it from inventory to preferred slot", "Stops crystalling when a player dies nearby", "Automatically equips a totem in your offhand and main hand if empty", "Automatically Places 2 anchors", "Equips a totem in offhand and optionally hotbar when hovering over one in inventory", "BlockESP", "ChatSpammer", "autoweapon", "BowAssist",
		"Throw Pot", "Pot Delay", "Silent Swap", "Automatically crafts items when crafting table is open", "Trap Save", "Target Mobs", "Target Players", "Reveals players who are invisible.", "The health at which the totem will be placed into your hand.", "Makes all attacks into critical strikes.",
		"Allows you to reach further.", "Radius that TriggerBot will trigger.", "Determines when AutoEat will trigger.", "Automatically switch to fishing rod before casting.", "Allows the player to walk on water.", "Prevents fall damage.", "Makes it so the user can jump very quickly.", "Automatically plants, fertilizes, and harvests crops.", "Syracruse Client", "Macro anchor",
		"Cw Crystal", "Fake cps", "Attack Delay", "Switch Delay", "Speed Multiplier", "Sword Delay", "Axe Delay", "Sticky Aim", "Slot selection", "Dysplays Hud",
		"Autodoublehand", "Legit Totem", "Switch Back", "Double Glowstone", "Height Expansion", "Width Expansion", "throw delay", "Vertical Speed", "Horizontal Speed", "Speed Delay",
		"Stop on Kill", "Equip Delay", "hit delay", "Auto Switch", "Attack Players", "Stop On Crystal", "Switches to totem if low on health", "Crystal Aura", "After you move your mouse aim assist will stop working for the selected amount of time", "Makes the CPS hud think you're legit",
		"Explode Delay", "No break Delay", "Force Totem", "Place Delay", "Auto Tpa", "Auto Spawner Sell", "player 3sp", "Storage 3SP", "Item ESP", "NoShieldDelay",
		"Elytra Predict", "Fast Swim", "WebMacro", "Silent Mace", "Crystal Clicker", "Firework Macro", "Place Chance", "Break Chance", "Particle Chance", "Attack Mobs",
		"Selected Slot", "Friend Key", "Player is friend", "Anti-Attack", "Anti-aim", "Stop at Target Vertical", "Stop at Target Horizontal", "Look at Nearest", "Wait on Move", "Aim At",
		"X Coords", "Y Coords", "Hud Timeout", "In Air", "Glowstone Misplace", "Anchor on Anchor", "E-chest click", "Default spam message", "Enable While Moving", "Only Blocks",
		"Aimassist", "Autototem", "Anti Resource Pack", "Crysta lAura", "fast place", "Auto crystal", "Auto shield breaker", "Auto loot", "Anchor macro", "Fast break",
		"Auto sprint", "Click Aimassist", "ＡｕｔｏＣｒｙｓｔａｌ", "Ａｕｔｏ Ｃｒｙｓｔａｌ", "ＡｕｔｏＨｉｔＣｒｙｓｔａｌ", "ＡｕｔｏＡｎｃｈｏｒ", "Ａｕｔｏ Ａｎｃｈｏｒ", "ＤｏｕｂｌｅＡｎｃｈｏｒ", "Ｄｏｕｂｌｅ Ａｎｃｈｏｒ", "ＳａｆｅＡｎｃｈｏｒ",
		"Ｓａｆｅ Ａｎｃｈｏｒ", "Ａｎｃｈｏｒ Ｍａｃｒｏ", "ＡｕｔｏＴｏｔｅｍ", "Ａｕｔｏ Ｔｏｔｅｍ", "ＨｏｖｅｒＴｏｔｅｍ", "Ｈｏｖｅｒ Ｔｏｔｅｍ", "ＩｎｖｅｎｔｏｒｙＴｏｔｅｍ", "Ａｕｔｏ Ｉｎｖｅｎｔｏｒｙ Ｔｏｔｅｍ", "Ａｕｔｏ Ｔｏｔｅｍ Ｈｉｔ", "ＡｕｔｏＰｏｔ",
		"Ａｕｔｏ Ｐｏｔ", "Ａｕｔｏ Ｐｏｔ Ｒｅｆｉｌｌ", "ＡｕｔｏＡｒｍｏｒ", "Ａｕｔｏ Ａｒｍｏｒ", "ＳｈｉｅｌｄＤｉｓａｂｌｅｒ", "Ｓｈｉｅｌｄ Ｄｉｓａｂｌｅｒ", "ＡｕｔｏＤｏｕｂｌｅＨａｎｄ", "Ａｕｔｏ Ｄｏｕｂｌｅ Ｈａｎｄ", "ＡｕｔｏＣｌｉｃｋｅｒ", "ＡｕｔｏＭａｃｅ",
		"Ａｕｔｏ Ｍａｃｅ", "ＭａｃｅＳｗａｐ", "Ｍａｃｅ Ｓｗａｐ", "Ｓｐｅａｒ Ｓｗａｐ", "Ａｕｔｏｍａｔｉｃａｌｌｙ ａｘｅ ａｎｄ ｍａｃｅ ｓｈｉｅｌｄｅｄ ｐｌａｙｅｒｓ", "Ｓｔｕｎ Ｓｌａｍ", "ＡｉｍＡｓｓｉｓｔ", "Ａｉｍ Ａｓｓｉｓｔ", "ＴｒｉｇｇｅｒＢｏｔ", "Ｔｒｉｇｇｅｒ Ｂｏｔ",
		"Ｓｉｌｅｎｔ Ｒｏｔａｔｉｏｎｓ", "ＦａｋｅＬａｇ", "Ｆａｋｅ Ｌａｇ", "Ｆａｋｅ Ｐｕｎｃｈ", "ＥｌｙｔｒａＳｗａｐ", "Ｅｌｙｔｒａ Ｓｗａｐ", "Ｗａｌｋｓｙ Ｏｐｔｉｍｉｚｅｒ", "ＫｅｙＰｅａｒｌ", "Ｋｅｙ Ｐｅａｒｌ", "Ｌｏｏｔ Ｙｅｅｔｅｒ",
		"Ｆａｓｔ Ｐｌａｃｅ", "Ｐｌａｃｅ ｂｌｏｃｋｓ ｆａｓｔｅｒ", "Ａｕｔｏ Ｂｒｅａｃｈ", "Ｆｒｅｅｃａｍ", "Ｍｏｖｅ ｆｒｅｅｌｙ ｔｈｒｏｕｇｈ ｗａｌｌｓ", "Ｎｏ Ｃｌｉｐ", "Ｆｒｅｅｚｅ Ｐｌａｙｅｒ", "ＬＷＦＨ Ｃｒｙｓｔａｌ", "Ａｃｔｉｖａｔｅ Ｋｅｙ", "Ｃｌｉｃｋ Ｓｉｍｕｌａｔｉｏｎ",
		"Ｏｎ ＲＭＢ", "Ｎｏ Ｃｏｕｎｔ Ｇｌｉｔｃｈ", "Ｎｏ Ｂｏｕｎｃｅ", "ＮｏＢｏｕｎｃｅ", "Ｒｅｍｏｖｅｓ ｔｈｅ ｃｒｙｓｔａｌ ｂｏｕｎｃｅ ａｎｉｍａｔｉｏｎ", "Ｐｌａｃｅ Ｄｅｌａｙ", "Ｂｒｅａｋ Ｄｅｌａｙ", "Ｆａｓｔ Ｍｏｄｅ", "Ｐｌａｃｅ Ｃｈａｎｃｅ", "Ｂｒｅａｋ Ｃｈａｎｃｅ",
		"Ｓｔｏｐ Ｏｎ Ｋｉｌｌ", "Ｄａｍａｇｅ Ｔｉｃｋ", "Ａｎｔｉ Ｗｅａｋｎｅｓｓ", "Ｐａｒｔｉｃｌｅ Ｃｈａｎｃｅ", "Ｔｒｉｇｇｅｒ Ｋｅｙ", "Ｓｗｉｔｃｈ Ｄｅｌａｙ", "Ｔｏｔｅｍ Ｓｌｏｔ", "Ｓｍｏｏｔｈ Ｒｏｔａｔｉｏｎｓ", "Ｒｏｔａｔｉｏｎ Ｓｐｅｅｄ", "Ｕｓｅ Ｅａｓｉｎｇ",
		"Ｅａｓｉｎｇ Ｓｔｒｅｎｇｔｈ", "Ｗｈｉｌｅ Ｕｓｅ", "Ｓｔｏｐ ｏｎ Ｋｉｌｌ", "Ｇｌｏｗｓｔｏｎｅ Ｄｅｌａｙ", "Ｇｌｏｗｓｔｏｎｅ Ｃｈａｎｃｅ", "Ｅｘｐｌｏｄｅ Ｄｅｌａｙ", "Ｅｘｐｌｏｄｅ Ｃｈａｎｃｅ", "Ｅｘｐｌｏｄｅ Ｓｌｏｔ", "Ｏｎｌｙ Ｃｈａｒｇｅ", "Ａｎｃｈｏｒ Ｍａｃｒｏ",
		"Ｒｅａｃｈ Ｄｉｓｔａｎｃｅ", "Ｍｉｎ Ｈｅｉｇｈｔ", "Ｍｉｎ Ｆａｌｌ Ｓｐｅｅｄ", "Ａｔｔａｃｋ Ｄｅｌａｙ", "Ｂｒｅａｃｈ Ｄｅｌａｙ", "Ｒｅｑｕｉｒｅ Ｅｌｙｔｒａ", "Ａｕｔｏ Ｓｗｉｔｃｈ Ｂａｃｋ", "Ｃｈｅｃｋ Ｌｉｎｅ ｏｆ Ｓｉｇｈｔ", "Ｏｎｌｙ Ｗｈｅｎ Ｆａｌｌｉｎｇ", "Ｒｅｑｕｉｒｅ Ｃｒｉｔ",
		"Ｓｈｏｗ Ｓｔａｔｕｓ Ｄｉｓｐｌａｙ", "Ｓｔｏｐ Ｏｎ Ｃｒｙｓｔａｌ", "Ｃｈｅｃｋ Ｓｈｉｅｌｄ", "Ｏｎ Ｐｏｐ", "Ｐｒｅｄｉｃｔ Ｄａｍａｇｅ", "Ｏｎ Ｇｒｏｕｎｄ", "Ｃｈｅｃｋ Ｐｌａｙｅｒｓ", "Ｐｒｅｄｉｃｔ Ｃｒｙｓｔａｌｓ", "Ｃｈｅｃｋ Ａｉｍ", "Ｃｈｅｃｋ Ｉｔｅｍｓ",
		"Ａｃｔｉｖａｔｅｓ Ａｂｏｖｅ", "Ｂｌａｔａｎｔ", "Ｆｏｒｃｅ Ｔｏｔｅｍ", "Ｓｔａｙ Ｏｐｅｎ Ｆｏｒ", "Ａｕｔｏ Ｉｎｖｅｎｔｏｒｙ Ｔｏｔｅｍ", "Ｏｎｌｙ Ｏｎ Ｐｏｐ", "Ｖｅｒｔｉｃａｌ Ｓｐｅｅｄ", "Ｓｗａｐ Ｓｐｅｅｄ", "Ｓｔｒｉｃｔ Ｏｎｅ－Ｔｉｃｋ", "Ｍａｃｅ Ｐｒｉｏｒｉｔｙ",
		"Ｍｉｎ Ｔｏｔｅｍｓ", "Ｍｉｎ Ｐｅａｒｌｓ", "Ｔｏｔｅｍ Ｆｉｒｓｔ", "Ｄｒｏｐ Ｉｎｔｅｒｖａｌ", "Ｒａｎｄｏｍ Ｐａｔｔｅｒｎ", "Ｌｏｏｔ Ｙｅｅｔｅｒ", "Ｈｏｒｉｚｏｎｔａｌ Ａｉｍ Ｓｐｅｅｄ", "Ｖｅｒｔｉｃａｌ Ａｉｍ Ｓｐｅｅｄ", "Ｉｎｃｌｕｄｅ Ｈｅａｄ", "Ｗｅｂ Ｄｅｌａｙ",
		"Ｈｏｌｄｉｎｇ Ｗｅｂ", "Ｎｏｔ Ｗｈｅｎ Ａｆｆｅｃｔｓ Ｐｌａｙｅｒ", "Ｈｉｔ Ｄｅｌａｙ", "Ｓｗｉｔｃｈ Ｂａｃｋ", "Ｒｅｑｕｉｒｅ Ｈｏｌｄ Ａｘｅ", "Ｆａｋｅ Ｐｕｎｃｈ", "ｐｌａｃｅＩｎｔｅｒｖａｌ", "ｂｒｅａｋＩｎｔｅｒｖａｌ", "ｓｔｏｐＯｎＫｉｌｌ", "ａｃｔｉｖａｔｅＯｎＲｉｇｈｔＣｌｉｃｋ",
		"ｄａｍａｇｅｔｉｃｋ", "ｈｏｌｄＣｒｙｓｔａｌ", "ｆａｋｅＰｕｎｃｈ", "Ｒｅｆｉｌｌｓ ｙｏｕｒ ｈｏｔｂａｒ ｗｉｔｈ ｐｏｔｉｏｎｓ", "Ｋｅｐｓ ｙｏｕ ｓｐｒｉｎｔｉｎｇ ａｔ ａｌｌ ｔｉｍｅｓ", "Ｐｌａｃｅｓ ａｎｃｈｏｒ， ｃｈａｒｇｅｓ ｉｔ， ｐｒｏｔｅｃｔｓ ｙｏｕ， ａｎｄ ｅｘｐｌｏｄｅｓ", "Ａｕｔｏ ｓｗａｐ ｔｏ ｓｐｅａｒ ｏｎ ａｔｔａｃｋ", "Ａｎｔｉ Ｗｅｂ", "ＡｕｔｏＷｅｂ", "Ｐｌａｃｅｓ Ｗｅｂｓ Ｏｎ Ｅｎｅｍｉｅｓ",
		"Ｍａｃｒｏ Ｋｅｙ", "Ａｕｔｏ Ｐｏｔ", "Auto Cart", "XP Macro", "Auto LavaingsMix", "Cart Trap", "Safe Cart", "LegitTridentFly", "AntiTrap", "AutoTreeFarmer",
		"AuctionSnipercla", "RTPBaseFinder", "Auto manages both hands for combat efficiency", "Standard placement macro", "REOFFHAND_TOTEM", "Attacks instantly when enemy pops a totem", "Advanced placement macro", "Expands entity hitboxes to make them easier to hit.", "Jumps when you take damage to reduce knockback.", "Breaks all spawners around you when players are nearby and dumps your inventory in an e-chest",
		"FakeScoreboard", "Undetectable Trident Fly. Requires Rain, RipTide", "Helps you escape traps by removing certain entities.", "Automatically sells items from your hotbar.", "AFK farms 2x2 spruce podzol patches with auto refill", "Automatically sells all items in your inventory.", "Snipes items on auction house for cheap", "Finds bases by digging down", "Automatically buys items from the common crate", "Automatically buys/sells shulkers and shulker shells with player targeting",
		"Automatically buys selected items from PVP shop category", "Target Bone", "Switch Target Key", "Prevents you from being kicked for being AFK by rotating your view", "AutoBoneOrder", "SilentHomeSetter", "Panic close the GUI instantly", "TunnelBaseFinder", "Amethyst ESP", "Mob ESP",
		"Sus ESP", "Hole ESP", "Anchor Macroà", "Triggerbot", "SpearSwap", "ChunkFinder", "Shield Breaker", "COMBAT/Shield Breaker/enabled", "Single anchor", "tuff chunk finder",
		"Pearl ESP", "automine", "sus chunk finder", "AutoCrystal", "Invtotem", "Piston ESP", "Swing Speed", "Manual tunnel", "breach swap", "swingspeed",
		"Base ESP", "Chunkfinder", "AH Sniper", "Trident ESP", "Bedrock hole ESP", "Light ESP", "Fake Pay", "Fake Payments", "Fake Roles", "Spawner Finder",
		"Stash Finder"
	};

	private static readonly HashSet<string> ExactMatchGenericFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "AnchorMacro", "AutoCrystal" };

	[DllImport("kernel32.dll")]
	private static extern nint OpenProcess(uint P_0, bool P_1, int P_2);

	[DllImport("kernel32.dll")]
	private static extern bool ReadProcessMemory(nint P_0, nint P_1, byte[] P_2, int P_3, out int P_4);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint P_0);

	[DllImport("kernel32.dll")]
	private static extern int VirtualQueryEx(nint P_0, nint P_1, out MBI P_2, uint P_3);

	[DllImport("dnsapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern int DnsGetCacheDataTable(out nint P_0);

	[DllImport("dnsapi.dll")]
	private static extern void DnsFree(nint P_0, int P_1);

	[DllImport("ntdll.dll")]
	private static extern int NtQuerySystemInformation(int P_0, nint P_1, int P_2, out int P_3);

	[DllImport("ntdll.dll")]
	private static extern int NtQueryObject(nint P_0, int P_1, nint P_2, int P_3, out int P_4);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool DuplicateHandle(nint P_0, nint P_1, nint P_2, out nint P_3, uint P_4, bool P_5, uint P_6);

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentProcess();

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern uint QueryDosDevice(string P_0, StringBuilder P_1, int P_2);

	private static void Main(string[] P_0)
	{
		try
		{
			Console.OutputEncoding = Encoding.UTF8;
			Console.Title = "Meow Client Fucker By Tonynoh";
			Console.Clear();
			PrintBanner();
			if (!IsAdmin())
			{
				C.W(ConsoleColor.DarkMagenta, "WARNING: Not running as administrator!");
				C.W(ConsoleColor.DarkMagenta, "Memory scanning requires elevated permissions.");
				Console.WriteLine();
				C.W(ConsoleColor.DarkMagenta, "Continue anyway? (Y/N): ", false);
				ConsoleKeyInfo consoleKeyInfo = Console.ReadKey();
				Console.WriteLine();
				if (consoleKeyInfo.Key != ConsoleKey.Y)
				{
					return;
				}
				Console.WriteLine();
			}
			C.W(ConsoleColor.White, "=== MEOW CLIENT FUCKER ===");
			Console.WriteLine();
			C.W(ConsoleColor.DarkMagenta, "[1] Start Scan");
			C.W(ConsoleColor.DarkMagenta, "[2] Exit");
			Console.WriteLine();
			C.W(ConsoleColor.DarkMagenta, "Select option: ", false);
			ConsoleKeyInfo consoleKeyInfo2;
			do
			{
				consoleKeyInfo2 = Console.ReadKey(true);
				if (consoleKeyInfo2.KeyChar == '1')
				{
					Console.WriteLine();
					RunFullScan();
					break;
				}
			}
			while (consoleKeyInfo2.KeyChar != '2');
		}
		catch (Exception ex)
		{
			C.W(ConsoleColor.DarkMagenta, "\nCRITICAL ERROR: " + ex.Message);
			C.W(ConsoleColor.DarkMagenta, "\nStack Trace:\n" + ex.StackTrace);
		}
	}

	private static void RunFullScan()
	{
		Console.Clear();
		PrintBanner();
		List<Process> list = Process.GetProcessesByName("javaw").Concat(Process.GetProcessesByName("java")).ToList();
		int count = list.Count;
		string text = count switch
		{
			0 => "[INFO] Minecraft is not running.", 
			1 => "[INFO] Found 1 Java process.", 
			_ => $"[INFO] Found {count} Java processes.", 
		};
		int num = 27 - text.Length / 2;
		if (num < 0)
		{
			num = 0;
		}
		string text2 = new string(' ', num) + text;
		Console.WriteLine();
		Console.ForegroundColor = ConsoleColor.White;
		Console.WriteLine(text2);
		Console.ResetColor();
		Console.WriteLine();
		bool flag = false;
		Dictionary<int, Dictionary<ClientDef, int>> dictionary = new Dictionary<int, Dictionary<ClientDef, int>>();
		Dictionary<int, Dictionary<string, int>> dictionary2 = new Dictionary<int, Dictionary<string, int>>();
		Dictionary<int, HashSet<string>> dictionary3 = new Dictionary<int, HashSet<string>>();
		ClientDef[] array = Clients.Where((ClientDef c) => c.Mode == ScanMode.DnsCache || c.Mode == ScanMode.Both).ToArray();
		Dictionary<ClientDef, int> dictionary4 = new Dictionary<ClientDef, int>();
		try
		{
			string text3 = ReadDnsCache().ToLowerInvariant();
			ClientDef[] array2 = array;
			foreach (ClientDef clientDef in array2)
			{
				string[] dnsStrings = clientDef.DnsStrings;
				for (int num3 = 0; num3 < dnsStrings.Length; num3++)
				{
					string text4 = dnsStrings[num3].ToLowerInvariant();
					if (text3.Contains(text4, StringComparison.Ordinal))
					{
						if (!dictionary4.ContainsKey(clientDef))
						{
							dictionary4[clientDef] = 0;
						}
						dictionary4[clientDef]++;
					}
				}
			}
		}
		catch (Exception ex)
		{
			C.W(ConsoleColor.DarkMagenta, "Failed to read DNS cache: " + ex.Message);
		}
		if (list.Count > 0)
		{
			ClientDef[] array3 = Clients.Where((ClientDef c) => c.Mode == ScanMode.Javaw || c.Mode == ScanMode.Both).ToArray();
			List<(byte[], ClientDef, string)> list2 = new List<(byte[], ClientDef, string)>();
			ClientDef[] array2 = array3;
			foreach (ClientDef clientDef2 in array2)
			{
				string[] dnsStrings = clientDef2.JavawStrings;
				foreach (string text5 in dnsStrings)
				{
					list2.Add((Encoding.UTF8.GetBytes(text5), clientDef2, text5));
					list2.Add((Encoding.Unicode.GetBytes(text5), clientDef2, text5));
				}
			}
			List<(byte[], string, bool)> list3 = (from f in GenericFlags.Distinct()
				select (sig: Encoding.UTF8.GetBytes(f), raw: f, exact: ExactMatchGenericFlags.Contains(f))).ToList();
			foreach (Process item3 in list)
			{
				try
				{
					_pbLine = -1;
					_pbDone = false;
					Console.CursorVisible = false;
					(Dictionary<ClientDef, int> clientHits, Dictionary<string, int> genericHits) tuple = ScanMemoryCombined(item3.Id, list2, list3, DrawProgressBar);
					Dictionary<ClientDef, int> item = tuple.clientHits;
					Dictionary<string, int> item2 = tuple.genericHits;
					Console.CursorVisible = true;
					Console.WriteLine();
					if (item.Count > 0)
					{
						if (!dictionary.ContainsKey(item3.Id))
						{
							dictionary[item3.Id] = new Dictionary<ClientDef, int>();
						}
						foreach (KeyValuePair<ClientDef, int> item4 in item)
						{
							if (!dictionary[item3.Id].ContainsKey(item4.Key))
							{
								dictionary[item3.Id][item4.Key] = 0;
							}
							dictionary[item3.Id][item4.Key] += item4.Value;
						}
					}
					if (item2.Count <= 0)
					{
						continue;
					}
					if (!dictionary2.ContainsKey(item3.Id))
					{
						dictionary2[item3.Id] = new Dictionary<string, int>();
					}
					foreach (KeyValuePair<string, int> item5 in item2)
					{
						if (!dictionary2[item3.Id].ContainsKey(item5.Key))
						{
							dictionary2[item3.Id][item5.Key] = 0;
						}
						dictionary2[item3.Id][item5.Key] += item5.Value;
					}
					HashSet<string> likelyChatNicknameFlags = GetLikelyChatNicknameFlags(item2.Keys, list.Select((Process p) => p.Id));
					if (likelyChatNicknameFlags.Count <= 0)
					{
						continue;
					}
					if (!dictionary3.ContainsKey(item3.Id))
					{
						dictionary3[item3.Id] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					}
					foreach (string item6 in likelyChatNicknameFlags)
					{
						dictionary3[item3.Id].Add(item6);
					}
				}
				catch (Exception ex2)
				{
					Console.CursorVisible = true;
					C.W(ConsoleColor.DarkMagenta, $"Warning: Could not scan PID {item3.Id}: {ex2.Message}");
				}
			}
		}
		HashSet<int> hashSet = new HashSet<int>(dictionary.Keys.Concat(dictionary2.Keys));
		bool flag2 = hashSet.Count > 0;
		bool flag3 = dictionary4.Count > 0;
		flag = flag2 | flag3;
		if (flag)
		{
			if (flag2)
			{
				Console.WriteLine();
				C.W(ConsoleColor.DarkMagenta, "Javaw Scan");
				Console.WriteLine();
				foreach (int item7 in hashSet)
				{
					bool num4 = dictionary.ContainsKey(item7) && dictionary[item7].Count > 0;
					bool flag4 = dictionary2.ContainsKey(item7) && dictionary2[item7].Count > 0;
					if (num4)
					{
						C.W(ConsoleColor.DarkGray, "=== CLIENT FLAGS ===");
						foreach (KeyValuePair<ClientDef, int> item8 in dictionary[item7])
						{
							ClientDef key = item8.Key;
							int value = item8.Value;
							string text6 = ((value == 1) ? "1 time" : $"{value} times");
							C.W(ConsoleColor.Magenta, "[!] ", false);
							C.W(key.StringColor, key.Name + " ", false);
							C.W(ConsoleColor.DarkGray, "found (" + text6 + ")");
						}
						Console.WriteLine();
					}
					if (!flag4)
					{
						continue;
					}
					C.W(ConsoleColor.DarkGray, "=== GENERIC FLAGS ===");
					bool flag5 = dictionary3.ContainsKey(item7);
					foreach (KeyValuePair<string, int> item9 in dictionary2[item7].OrderBy((KeyValuePair<string, int> x) => x.Key, StringComparer.OrdinalIgnoreCase))
					{
						string text7 = ((item9.Value == 1) ? "1 time" : $"{item9.Value} times");
						bool flag6 = flag5 && dictionary3[item7].Contains(item9.Key);
						C.W(ConsoleColor.DarkCyan, "[~] ", false);
						C.W(ConsoleColor.White, item9.Key + " module ", false);
						C.W(ConsoleColor.DarkGray, "found (" + text7 + ")", !flag6);
						if (flag6)
						{
							C.W(ConsoleColor.Yellow, " ⚠\ufe0f possible false positive: chat/nickname (found in latest.log)");
						}
					}
					Console.WriteLine();
				}
			}
			if (flag3)
			{
				Console.WriteLine();
				C.W(ConsoleColor.DarkMagenta, "DNS Cache Scan");
				Console.WriteLine();
				C.W(ConsoleColor.DarkGray, "=== CLIENT FLAGS ===");
				foreach (KeyValuePair<ClientDef, int> item10 in dictionary4)
				{
					ClientDef key2 = item10.Key;
					int value2 = item10.Value;
					string text8 = ((value2 == 1) ? "1 time" : $"{value2} times");
					C.W(ConsoleColor.Magenta, "[!] ", false);
					C.W(key2.StringColor, key2.Name + " ", false);
					C.W(ConsoleColor.DarkGray, "found (" + text8 + ")");
				}
				Console.WriteLine();
			}
		}
		Console.WriteLine();
		if (!flag)
		{
			C.W(ConsoleColor.Green, "[ CLEAN ] Javaw & DNS Cache Clean");
		}
		Console.WriteLine();
		Console.WriteLine();
		C.W(ConsoleColor.White, "Run JournalTrace to check USN Journal? (Y/N): ", false);
		ConsoleKeyInfo consoleKeyInfo = Console.ReadKey();
		Console.WriteLine();
		if (consoleKeyInfo.Key == ConsoleKey.Y)
		{
			try
			{
				string text9 = Path.Combine(Path.GetTempPath(), "JournalTraceTool");
				if (!Directory.Exists(text9))
				{
					Directory.CreateDirectory(text9);
				}
				string text10 = Path.Combine(text9, "JournalTrace.exe");
				if (!File.Exists(text10))
				{
					Console.WriteLine();
					C.W(ConsoleColor.DarkMagenta, "Downloading JournalTrace.exe... ", false);
					using HttpClient httpClient = new HttpClient();
					byte[] result = httpClient.GetByteArrayAsync("https://github.com/spokwn/JournalTrace/releases/latest/download/JournalTrace.exe").GetAwaiter().GetResult();
					File.WriteAllBytes(text10, result);
					C.W(ConsoleColor.White, "✓ Done");
				}
				Console.WriteLine();
				C.W(ConsoleColor.White, "Launching JournalTrace...");
				Console.WriteLine();
				Process? process = Process.Start(new ProcessStartInfo
				{
					FileName = text10,
					WorkingDirectory = text9,
					UseShellExecute = true,
					Verb = "runas"
				});
				C.W(ConsoleColor.DarkMagenta, "JournalTrace is running — filter by .jar to find replace mods.");
				Console.WriteLine();
				process?.WaitForExit();
				Console.WriteLine();
			}
			catch (Win32Exception)
			{
				Console.WriteLine();
				C.W(ConsoleColor.DarkMagenta, "Administrator privileges required for JournalTrace!");
				Console.WriteLine();
			}
			catch (Exception ex4)
			{
				Console.WriteLine();
				C.W(ConsoleColor.DarkMagenta, "Error: " + ex4.Message);
				Console.WriteLine();
			}
		}
		else
		{
			Console.WriteLine();
		}
		PrintFooter();
	}

	private static bool IsJavaIdentifierChar(byte P_0)
	{
		if ((P_0 < 65 || P_0 > 90) && (P_0 < 97 || P_0 > 122) && (P_0 < 48 || P_0 > 57) && P_0 != 46 && P_0 != 47 && P_0 != 95 && P_0 != 45 && P_0 != 36)
		{
			return P_0 == 64;
		}
		return true;
	}

	private static (Dictionary<ClientDef, int> clientHits, Dictionary<string, int> genericHits) ScanMemoryCombined(int P_0, List<(byte[] sig, ClientDef client, string rawStr)> P_1, List<(byte[] sig, string raw, bool exact)> P_2, Action<double> P_3)
	{
		Dictionary<ClientDef, int> dictionary = new Dictionary<ClientDef, int>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		nint num = OpenProcess(1040u, false, P_0);
		if (num == IntPtr.Zero)
		{
			return (clientHits: dictionary, genericHits: dictionary2);
		}
		byte[] array = ArrayPool<byte>.Shared.Rent(4194304);
		try
		{
			AhoCorasick ahoCorasick = new AhoCorasick();
			int count = P_1.Count;
			for (int i = 0; i < count; i++)
			{
				ahoCorasick.Add(P_1[i].sig, i);
			}
			for (int j = 0; j < P_2.Count; j++)
			{
				ahoCorasick.Add(P_2[j].sig, count + j);
			}
			ahoCorasick.Build();
			int num2 = count + P_2.Count;
			List<MBI> readableRegions = GetReadableRegions(num, out var num3);
			long num4 = 0L;
			long num5 = 0L;
			foreach (MBI item4 in readableRegions)
			{
				if (dictionary.Count + dictionary2.Count == num2)
				{
					break;
				}
				long num6 = ((IntPtr)item4.RegionSize).ToInt64();
				long num7 = 0L;
				while (num7 < num6 && dictionary.Count + dictionary2.Count != num2)
				{
					int num8 = (int)Math.Min(4194304L, num6 - num7);
					nint num9 = new IntPtr(((IntPtr)item4.BaseAddress).ToInt64() + num7);
					if (ReadProcessMemory(num, num9, array, num8, out var num10) && num10 > 0)
					{
						num4 += num10;
						long tickCount = Environment.TickCount64;
						if (P_3 != null && tickCount - num5 >= 120)
						{
							P_3((double)num4 / (double)num3);
							num5 = tickCount;
						}
						foreach (var (num11, num12) in ahoCorasick.Search(array, num10))
						{
							if (num11 < count)
							{
								int num13 = P_1[num11].sig.Length;
								int num14 = num12 - num13 + 1;
								bool num15 = num14 <= 0 || !IsJavaIdentifierChar(array[num14 - 1]);
								bool flag = num12 + 1 >= num10 || !IsJavaIdentifierChar(array[num12 + 1]);
								if (!num15 || !flag)
								{
									continue;
								}
								string item = P_1[num11].rawStr;
								bool flag2 = false;
								string[] vanillaPackages = VanillaPackages;
								foreach (string text in vanillaPackages)
								{
									if (item.StartsWith(text, StringComparison.OrdinalIgnoreCase))
									{
										flag2 = true;
										break;
									}
								}
								if (!flag2)
								{
									ClientDef item2 = P_1[num11].client;
									if (!dictionary.ContainsKey(item2))
									{
										dictionary[item2] = 0;
									}
									dictionary[item2]++;
								}
								continue;
							}
							int num16 = num11 - count;
							(byte[], string, bool) tuple2 = P_2[num16];
							if (tuple2.Item3)
							{
								int num17 = tuple2.Item1.Length;
								int num18 = num12 - num17 + 1;
								bool num19 = num18 <= 0 || !IsJavaIdentifierChar(array[num18 - 1]);
								bool flag3 = num12 + 1 >= num10 || !IsJavaIdentifierChar(array[num12 + 1]);
								if (!num19 || !flag3)
								{
									continue;
								}
							}
							string item3 = tuple2.Item2;
							if (!dictionary2.ContainsKey(item3))
							{
								dictionary2[item3] = 0;
							}
							dictionary2[item3]++;
						}
					}
					num7 += num8;
					Thread.Sleep(0);
				}
			}
			P_3?.Invoke(1.0);
		}
		catch
		{
		}
		finally
		{
			CloseHandle(num);
			ArrayPool<byte>.Shared.Return(array);
		}
		return (clientHits: dictionary, genericHits: dictionary2);
	}

	private static bool TryQueryObjectTypeName(nint P_0, int P_1, out string P_2)
	{
		string result = null;
		try
		{
			Task.Run(() =>
			{
				nint num = Marshal.AllocHGlobal(4096);
				try
				{
					if (NtQueryObject(P_0, 2, num, 4096, out var _) == 0)
					{
						UNICODE_STRING uNICODE_STRING = Marshal.PtrToStructure<UNICODE_STRING>(num);
						if (uNICODE_STRING.Buffer != IntPtr.Zero && uNICODE_STRING.Length > 0)
						{
							result = Marshal.PtrToStringUni(uNICODE_STRING.Buffer, uNICODE_STRING.Length / 2);
						}
					}
				}
				catch
				{
				}
				finally
				{
					Marshal.FreeHGlobal(num);
				}
			}).Wait(P_1);
		}
		catch
		{
		}
		P_2 = result;
		return !string.IsNullOrEmpty(result);
	}

	private static bool TryQueryObjectName(nint P_0, int P_1, out string P_2)
	{
		string result = null;
		try
		{
			Task.Run(() =>
			{
				int num = 4096;
				nint num2 = Marshal.AllocHGlobal(num);
				try
				{
					int num3 = NtQueryObject(P_0, 1, num2, num, out var num4);
					if (num3 == -1073741820 && num4 > 0)
					{
						Marshal.FreeHGlobal(num2);
						num = num4 + 16;
						num2 = Marshal.AllocHGlobal(num);
						num3 = NtQueryObject(P_0, 1, num2, num, out num4);
					}
					if (num3 == 0)
					{
						UNICODE_STRING uNICODE_STRING = Marshal.PtrToStructure<UNICODE_STRING>(num2);
						if (uNICODE_STRING.Buffer != IntPtr.Zero && uNICODE_STRING.Length > 0)
						{
							result = Marshal.PtrToStringUni(uNICODE_STRING.Buffer, uNICODE_STRING.Length / 2);
						}
					}
				}
				catch
				{
				}
				finally
				{
					Marshal.FreeHGlobal(num2);
				}
			}).Wait(P_1);
		}
		catch
		{
		}
		P_2 = result;
		return !string.IsNullOrEmpty(result);
	}

	private static string ConvertNtPathToDosPath(string P_0)
	{
		try
		{
			string[] logicalDrives = Environment.GetLogicalDrives();
			for (int i = 0; i < logicalDrives.Length; i++)
			{
				string text = logicalDrives[i].TrimEnd('\\');
				StringBuilder stringBuilder = new StringBuilder(1024);
				if (QueryDosDevice(text, stringBuilder, stringBuilder.Capacity) != 0)
				{
					string text2 = stringBuilder.ToString();
					if (!string.IsNullOrEmpty(text2) && P_0.StartsWith(text2, StringComparison.OrdinalIgnoreCase) && P_0.Length > text2.Length)
					{
						return text + P_0.Substring(text2.Length);
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static List<string> FindLatestLogPathsViaHandles(IEnumerable<int> P_0)
	{
		List<string> list = new List<string>();
		HashSet<int> hashSet = new HashSet<int>(P_0);
		if (hashSet.Count == 0)
		{
			return list;
		}
		nint num = IntPtr.Zero;
		int num2 = 1048576;
		Dictionary<int, nint> dictionary = new Dictionary<int, nint>();
		try
		{
			int num3 = 0;
			int num4;
			do
			{
				if (num != IntPtr.Zero)
				{
					Marshal.FreeHGlobal(num);
					num = IntPtr.Zero;
				}
				num = Marshal.AllocHGlobal(num2);
				num4 = NtQuerySystemInformation(64, num, num2, out var num5);
				if (num4 != -1073741820)
				{
					break;
				}
				num2 = Math.Max(num2 * 2, num5 + 65536);
				num3++;
			}
			while (num3 < 10);
			if (num4 != 0 || num == IntPtr.Zero)
			{
				return list;
			}
			long num6 = Marshal.ReadIntPtr(num);
			int num7 = Marshal.SizeOf(typeof(SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX));
			nint num8 = IntPtr.Add(num, 8 * 2);
			nint currentProcess = GetCurrentProcess();
			for (long num9 = 0L; num9 < num6; num9++)
			{
				nint num10 = IntPtr.Add(num8, (int)(num9 * num7));
				SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX sYSTEM_HANDLE_TABLE_ENTRY_INFO_EX;
				try
				{
					sYSTEM_HANDLE_TABLE_ENTRY_INFO_EX = Marshal.PtrToStructure<SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX>(num10);
				}
				catch
				{
					break;
				}
				int num11 = (int)((IntPtr)sYSTEM_HANDLE_TABLE_ENTRY_INFO_EX.UniqueProcessId).ToInt64();
				if (!hashSet.Contains(num11))
				{
					continue;
				}
				if (!dictionary.TryGetValue(num11, out var num12))
				{
					num12 = (dictionary[num11] = OpenProcess(64u, false, num11));
				}
				if (num12 == IntPtr.Zero || !DuplicateHandle(num12, sYSTEM_HANDLE_TABLE_ENTRY_INFO_EX.HandleValue, currentProcess, out var num14, 0u, false, 2u))
				{
					continue;
				}
				try
				{
					if (TryQueryObjectTypeName(num14, 100, out var text) && string.Equals(text, "File", StringComparison.OrdinalIgnoreCase) && TryQueryObjectName(num14, 150, out var text2) && !string.IsNullOrEmpty(text2) && text2.EndsWith("latest.log", StringComparison.OrdinalIgnoreCase))
					{
						string text3 = ConvertNtPathToDosPath(text2);
						if (!string.IsNullOrEmpty(text3))
						{
							list.Add(text3);
						}
					}
				}
				finally
				{
					CloseHandle(num14);
				}
			}
		}
		catch
		{
		}
		finally
		{
			if (num != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(num);
			}
			foreach (KeyValuePair<int, nint> item in dictionary)
			{
				if (item.Value != IntPtr.Zero)
				{
					CloseHandle(item.Value);
				}
			}
		}
		return list.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static List<string> FindCandidateLatestLogs()
	{
		List<string> candidates = new List<string>();
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
		string folderPath2 = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		string folderPath3 = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
		AddIfExists(Path.Combine(folderPath, ".minecraft", "logs", "latest.log"));
		AddIfExists(Path.Combine(folderPath, ".lunarclient", "logs", "latest.log"));
		AddIfExists(Path.Combine(folderPath2, ".lunarclient", "logs", "latest.log"));
		string[] array = new string[2]
		{
			Path.Combine(folderPath, ".lunarclient", "offline"),
			Path.Combine(folderPath2, ".lunarclient", "offline")
		};
		foreach (string text in array)
		{
			try
			{
				if (!Directory.Exists(text))
				{
					continue;
				}
				foreach (string item in Directory.EnumerateDirectories(text))
				{
					AddIfExists(Path.Combine(item, "logs", "latest.log"));
				}
			}
			catch
			{
			}
		}
		AddIfExists(Path.Combine(folderPath, "Badlion Client", "logs", "latest.log"));
		AddIfExists(Path.Combine(folderPath, ".minecraft", "Badlion Client", "logs", "latest.log"));
		ScanInstancesDir(Path.Combine(folderPath3, "curseforge", "minecraft", "Instances"), "logs");
		ScanInstancesDir(Path.Combine(folderPath, "PrismLauncher", "instances"), Path.Combine(".minecraft", "logs"));
		ScanInstancesDir(Path.Combine(folderPath, ".multimc", "instances"), Path.Combine(".minecraft", "logs"));
		return candidates;
		void AddIfExists(string P_0)
		{
			try
			{
				if (File.Exists(P_0))
				{
					candidates.Add(P_0);
				}
			}
			catch
			{
			}
		}
		void ScanInstancesDir(string P_0, string P_1)
		{
			try
			{
				if (!Directory.Exists(P_0))
				{
					return;
				}
				foreach (string item2 in Directory.EnumerateDirectories(P_0))
				{
					AddIfExists(Path.Combine(item2, P_1, "latest.log"));
				}
			}
			catch
			{
			}
		}
	}

	private static string GetLogContextBlob(IEnumerable<int> P_0)
	{
		if (_logContextLoaded)
		{
			return _logContextBlobCache;
		}
		_logContextLoaded = true;
		try
		{
			List<string> list = FindLatestLogPathsViaHandles(P_0);
			if (list.Count == 0)
			{
				list = FindCandidateLatestLogs();
			}
			if (list.Count == 0)
			{
				return null;
			}
			string text = null;
			DateTime dateTime = DateTime.MinValue;
			foreach (string item in list)
			{
				try
				{
					DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(item);
					if (lastWriteTimeUtc > dateTime)
					{
						dateTime = lastWriteTimeUtc;
						text = item;
					}
				}
				catch
				{
				}
			}
			if (text == null)
			{
				return null;
			}
			_logContextPathUsed = text;
			StringBuilder stringBuilder = new StringBuilder();
			using (FileStream fileStream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			{
				using StreamReader streamReader = new StreamReader(fileStream, Encoding.UTF8);
				string text2;
				while ((text2 = streamReader.ReadLine()) != null)
				{
					if (text2.IndexOf("[CHAT]", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("joined the game", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("left the game", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("UUID of player", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						stringBuilder.AppendLine(text2);
					}
				}
			}
			_logContextBlobCache = ((stringBuilder.Length > 0) ? stringBuilder.ToString() : null);
			return _logContextBlobCache;
		}
		catch
		{
			return null;
		}
	}

	private static HashSet<string> GetLikelyChatNicknameFlags(IEnumerable<string> P_0, IEnumerable<int> P_1)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string logContextBlob = GetLogContextBlob(P_1);
		if (string.IsNullOrEmpty(logContextBlob))
		{
			return hashSet;
		}
		foreach (string item in P_0)
		{
			if (logContextBlob.IndexOf(item, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				hashSet.Add(item);
			}
		}
		return hashSet;
	}

	private static string ReadDnsCache()
	{
		if (DnsGetCacheDataTable(out var num) == 0 && num != IntPtr.Zero)
		{
			StringBuilder stringBuilder = new StringBuilder();
			nint num2 = num;
			while (num2 != IntPtr.Zero)
			{
				DNS_CACHE_ENTRY dNS_CACHE_ENTRY = Marshal.PtrToStructure<DNS_CACHE_ENTRY>(num2);
				if (!string.IsNullOrEmpty(dNS_CACHE_ENTRY.pszName))
				{
					stringBuilder.AppendLine(dNS_CACHE_ENTRY.pszName);
				}
				num2 = dNS_CACHE_ENTRY.pNext;
			}
			DnsFree(num, 0);
			return stringBuilder.ToString();
		}
		return ReadDnsCacheViaIpconfig();
	}

	private static string ReadDnsCacheViaIpconfig()
	{
		using Process process = Process.Start(new ProcessStartInfo("ipconfig", "/displaydns")
		{
			RedirectStandardOutput = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.GetEncoding(Console.OutputEncoding.CodePage)
		});
		string result = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		return result;
	}

	private static List<MBI> GetReadableRegions(nint P_0, out long P_1)
	{
		List<MBI> list = new List<MBI>();
		P_1 = 0L;
		nint num = IntPtr.Zero;
		int num2 = Marshal.SizeOf(typeof(MBI));
		MBI mBI;
		while (VirtualQueryEx(P_0, num, out mBI, (uint)num2) != 0)
		{
			bool flag = mBI.State == 4096;
			bool flag2 = (mBI.Protect & 0x66) != 0;
			if (flag & flag2)
			{
				long num3 = ((IntPtr)mBI.RegionSize).ToInt64();
				if (num3 > 0)
				{
					list.Add(mBI);
					P_1 += num3;
				}
			}
			num = new IntPtr(((IntPtr)mBI.BaseAddress).ToInt64() + ((IntPtr)mBI.RegionSize).ToInt64());
		}
		return list;
	}

	private static bool IsAdmin()
	{
		try
		{
			return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	private static void DrawProgressBar(double pct)
	{
		if (!_pbDone)
		{
			int num = 42;
			int num2 = (int)((double)num * pct);
			if (_pbLine == -1)
			{
				_pbLine = Console.CursorTop;
			}
			Console.SetCursorPosition(0, _pbLine);
			Console.ForegroundColor = ConsoleColor.DarkMagenta;
			Console.Write("  Scanning  ▐");
			Console.Write(new string('█', num2));
			Console.Write(new string('░', num - num2));
			Console.Write($"  {pct * 100.0,3:F0}%  ");
			Console.ResetColor();
			if (pct >= 1.0)
			{
				Console.SetCursorPosition(0, _pbLine + 1);
				_pbDone = true;
				_pbLine = -1;
			}
		}
	}

	private static void PrintBanner()
	{
		Console.ForegroundColor = ConsoleColor.DarkMagenta;
		Console.WriteLine("\r\n ███╗   ███╗███████╗ ██████╗ ██╗    ██╗\r\n ████╗ ████║██╔════╝██╔═══██╗██║    ██║\r\n ██╔████╔██║█████╗  ██║   ██║██║ █╗ ██║\r\n ██║╚██╔╝██║██╔══╝  ██║   ██║██║███╗██║\r\n ██║ ╚═╝ ██║███████╗╚██████╔╝╚███╔███╔╝\r\n ╚═╝     ╚═╝╚══════╝ ╚═════╝  ╚══╝╚══╝\r\n  ██████╗██╗     ██╗███████╗███╗   ██╗████████╗\r\n ██╔════╝██║     ██║██╔════╝████╗  ██║╚══██╔══╝\r\n ██║     ██║     ██║█████╗  ██╔██╗ ██║   ██║   \r\n ██║     ██║     ██║██╔══╝  ██║╚██╗██║   ██║   \r\n ╚██████╗███████╗██║███████╗██║ ╚████║   ██║   \r\n  ╚═════╝╚══════╝╚═╝╚══════╝╚═╝  ╚═══╝   ╚═╝  \r\n ███████╗██╗   ██╗ ██████╗██╗  ██╗███████╗██████╗\r\n ██╔════╝██║   ██║██╔════╝██║ ██╔╝██╔════╝██╔══██╗\r\n █████╗  ██║   ██║██║     █████╔╝ █████╗  ██████╔╝\r\n ██╔══╝  ██║   ██║██║     ██╔═██╗ ██╔══╝  ██╔══██╗\r\n ██║     ╚██████╔╝╚██████╗██║  ██╗███████╗██║  ██║\r\n ╚═╝      ╚═════╝  ╚═════╝╚═╝  ╚═╝╚══════╝╚═╝  ╚═╝\r\n");
		Console.ResetColor();
		Console.ForegroundColor = ConsoleColor.DarkMagenta;
		Console.WriteLine("                       \\    /\\");
		Console.WriteLine("                        )  ( ')");
		Console.WriteLine("                       (  /  )");
		Console.WriteLine("                        \\(__)|");
		Console.WriteLine();
		Console.WriteLine("                Made with ♥ by Tonynoh");
		Console.WriteLine();
		Console.ResetColor();
	}

	private static void PrintFooter()
	{
		Console.WriteLine();
		C.W(ConsoleColor.White, "\ud83d\udca4  Created by Tonynoh");
		C.W(ConsoleColor.White, "\ud83d\udcac  Discord:  tonyboy90_");
		C.W(ConsoleColor.White, "\ud83d\udd17  GitHub:   MeowTonynoh");
		C.W(ConsoleColor.White, "\ud83c\udfa5  YouTube:  tonynoh-07");
		Console.WriteLine();
		C.W(ConsoleColor.DarkMagenta, "Press any key to exit...");
		Console.ReadKey();
	}
}
