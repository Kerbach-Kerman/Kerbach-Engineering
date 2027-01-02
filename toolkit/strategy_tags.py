"""The fixed words that the strategy mod looks for in every part's tags: era, country, role.

Usage: python strategy_tags.py GameData/KerbachEngineering [toolkit]   puts them into every part's .cfg and checks the result.
The scripts that write a .cfg call tagged() on its text, so a rebuild keeps them. A new part needs a line in PARTS first.
Never rename a part: saved craft and the strategy mod refer to the names.

Era = when this version entered service, the earliest if several fit: ke_ww1 to 1918, ke_interwar to August 1939,
ke_ww2early to the end of 1942, ke_ww2late 1943 to 1945, ke_postwar after that.
Country (two joined by + when both really built or used it) = where it was designed or, for a licensed type, whose version it is; '' for ammo that guns of several countries share.
"""
import glob, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import engine_choices
ERAS = 'ww1 interwar ww2early ww2late postwar'.split()
COUNTRIES = 'us uk de ussr jp it fr'.split()
ROLES = 'engine gun turret bomb rocket torpedo ammo cockpit missile radar tank ship'.split()

# role: part name, era, country (two countries: uk+us)
PARTS = {name: (era, country, role) for role, table in dict(
    engine='''
        kerbachEngine_propeller ww1;    kerbachEngine_jet ww2late;
        kerbachDesign_radial_ww1 ww1;   kerbachDesign_radial_interwar interwar; kerbachDesign_radial_ww2early ww2early; kerbachDesign_radial_ww2late ww2late; kerbachDesign_radial_postwar postwar;
        kerbachDesign_v_ww1 ww1;   kerbachDesign_v_interwar interwar; kerbachDesign_v_ww2early ww2early; kerbachDesign_v_ww2late ww2late; kerbachDesign_v_postwar postwar;
        kerbachDesign_invv_ww1 ww1;   kerbachDesign_invv_interwar interwar; kerbachDesign_invv_ww2early ww2early; kerbachDesign_invv_ww2late ww2late; kerbachDesign_invv_postwar postwar;
        kerbach_clerget9b ww1 fr;       kerbach_oberursel ww1 de;      kerbach_mercedes_d3a ww1 de;  kerbach_hispano8be ww1 fr
        kerbach_falcon ww1 uk;          kerbach_liberty ww1 us;        kerbach_liberty_pusher ww1 us; kerbach_a74 interwar it
        kerbach_r1830 ww2early us;      kerbach_r1820 ww2early us;     kerbach_v1710 ww2early us;    kerbach_r2800 ww2early us
        kerbach_merlin ww2early uk+us;  kerbach_sabre ww2early uk;     kerbach_db605 ww2early de;    kerbach_bmw801 ww2early de
        kerbach_vk105 ww2early ussr;    kerbach_sakae12 ww2early jp
        kerbach_am38 ww2early ussr;  kerbach_am42 ww2late ussr;  kerbach_jumo213 ww2late de;     kerbach_merlin3 ww2early uk;   kerbach_jumo211 ww2early de;  kerbach_bmw6 interwar de;  kerbach_kestrel interwar uk
        kerbach_ash82 ww2late ussr;     kerbach_r2800_four ww2late us; kerbach_centaurus ww2late uk;  kerbach_hercules ww2late uk;  kerbach_r3350 postwar us; kerbach_jumo004 ww2late de;   kerbach_hwk509 ww2late de
        kerbach_ne20 ww2late jp;        kerbach_j31 ww2late us;        kerbach_j33 ww2late us
        kerbach_derwent5 postwar uk;    kerbach_yj93 postwar us;       kerbach_nk12 postwar ussr
        kerbach_j47 postwar us;         kerbach_avon postwar uk;       kerbach_rd45f postwar ussr;   kerbach_vk1f postwar ussr;    kerbach_welland ww2late uk
        kerbach_jupiter7 interwar uk+de+ussr; kerbach_r1340 interwar us; kerbach_bmw132 ww2early de;  kerbach_m62 ww2early ussr;    kerbach_mercury ww2early uk''',
    gun='''
        kerbachDesign_gun_ww1 ww1; kerbachDesign_gun_interwar interwar; kerbachDesign_gun_ww2early ww2early; kerbachDesign_gun_ww2late ww2late; kerbachDesign_gun_postwar postwar;
        kerbachDesign_gun_ww1_loader ww1; kerbachDesign_gun_interwar_loader interwar; kerbachDesign_gun_ww2early_loader ww2early; kerbachDesign_gun_ww2late_loader ww2late; kerbachDesign_gun_postwar_loader postwar;
        kerbach_mg17 interwar de;       kerbach_shkas interwar ussr;   kerbach_mg131 ww2early de;    kerbach_ubs ww2early ussr
        kerbach_vickers_s ww2late uk;   kerbach_aden postwar uk;       kerbach_m39 postwar us;       kerbach_nr30 postwar ussr
        kerbach_ww1_vickers ww1 uk;     kerbach_ww1_lmg0815 ww1 de
        kerbach_anm2 interwar us;       kerbach_browning303 interwar uk; kerbach_shvak interwar ussr; kerbach_breda interwar it
        kerbach_hispano ww2early uk;    kerbach_mg151 ww2early de;     kerbach_vya23 ww2early ussr;  kerbach_type99 ww2early jp
        kerbach_ho103 ww2early jp;      kerbach_m4 ww2early us;        kerbach_mk108 ww2late de
        kerbach_big_molins ww2late uk;  kerbach_big_ansaldo ww2late it; kerbach_big_ns45 ww2late ussr
        kerbach_big_bk75 ww2late de;    kerbach_big_ho401 ww2late jp;  kerbach_big_t13e1 ww2late us
        kerbachTank_mount ww1;
        kerbachTank_m1916 ww1 fr;       kerbachTank_qf3pdr interwar uk; kerbachTank_pak36 interwar de; kerbachTank_k20 interwar ussr
        kerbachTank_kwk38 ww2early de;  kerbachTank_m6 ww2early us;    kerbachTank_qf2pdr ww2early uk; kerbachTank_f34 ww2early ussr
        kerbachTank_kwk36 ww2late de;   kerbachTank_zis53 ww2late ussr; kerbachTank_m3_90 ww2late us
        kerbachTank_qf20pdr postwar uk; kerbachTank_l1 postwar uk+us;  kerbachTank_d25ta postwar ussr''',
    turret='''
        kerbachDesign_ww1_turret ww1; kerbachDesign_interwar_turret interwar; kerbachDesign_ww2early_turret ww2early; kerbachDesign_ww2late_turret ww2late; kerbachDesign_postwar_turret postwar
        kerbachDesign_ww1_loader_turret ww1; kerbachDesign_interwar_loader_turret interwar; kerbachDesign_ww2early_loader_turret ww2early; kerbachDesign_ww2late_loader_turret ww2late; kerbachDesign_postwar_loader_turret postwar
        kerbachDesign_ww1_remote_turret ww1; kerbachDesign_interwar_remote_turret interwar; kerbachDesign_ww2early_remote_turret ww2early; kerbachDesign_ww2late_remote_turret ww2late; kerbachDesign_postwar_remote_turret postwar
        kerbachShipGun_ww1 ww1; kerbachShipGun_interwar interwar; kerbachShipGun_ww2early ww2early; kerbachShipGun_ww2late ww2late; kerbachShipGun_postwar postwar
        kerbach_mg15_turret interwar de; kerbach_shkas_turret interwar ussr; kerbach_edl131_turret ww2late de; kerbach_b36_turret postwar us
        kerbach_ww1_lewis_turret ww1 uk; kerbach_ww1_parabellum_turret ww1 de
        kerbach_anm2_ball interwar us; kerbach_browning303_ball interwar uk; kerbach_mg15_ball interwar de
        kerbach_anm2_turret interwar us; kerbach_browning303_turret interwar uk; kerbach_breda_turret interwar it
        kerbach_mg131_turret ww2early de; kerbach_ubt_turret ww2early ussr; kerbach_ho103_turret ww2early jp
        kerbach_twin50_turret ww2early us; kerbach_defiant_turret ww2early uk; kerbach_hdl151_turret ww2early de
        kerbach_mv3_turret ww2early ussr; kerbach_pe8_turret ww2early ussr; kerbach_delta_turret ww2early it
        kerbach_g4m_turret ww2late jp;  kerbach_bristol_turret postwar uk''',
    bomb='''
        kerbachBomb_cooper ww1 uk;      kerbachBomb_puw12 ww1 de
        kerbachBomb_sc50 interwar de;   kerbachBomb_sc250 interwar de; kerbachBomb_fab100 interwar ussr; kerbachBomb_type97 interwar jp
        kerbachBomb_anm64 ww2early us;  kerbachBomb_anm65 ww2early us; kerbachBomb_sc1000 ww2early de; kerbachBomb_sc2500 ww2early de
        kerbachBomb_hc4000 ww2early uk; kerbachBomb_type99 ww2early jp; kerbachBomb_fab5000 ww2late ussr
        kerbachBomb_gp250 interwar uk;  kerbachBomb_anm30 interwar us; kerbachBomb_gp500 ww2early uk
        kerbachBomb_fab250 ww2early ussr; kerbachBomb_fab1000 ww2early ussr; kerbachBomb_anm56 ww2late us''',
    rocket='''
        kerbachRocket_rs132 interwar ussr; kerbachRocket_rp3 ww2late uk; kerbachRocket_hvar ww2late us
        kerbachRocket_r4m ww2late de;   kerbachRocket_wgr21 ww2late de
        kerbachRocket_m8 ww2late us;    kerbachRocket_s5 postwar ussr''',
    torpedo='''
        kerbachTorpedo_mark12 interwar uk; kerbachTorpedo_mark13 ww2early us; kerbachTorpedo_type91 ww2early jp''',
    missile='''
        kerbachMissile_fritzx ww2late de; kerbachMissile_azon ww2late us; kerbachMissile_wasserfall ww2late de; kerbachMissile_wasserfall_stand ww2late de; kerbachMissile_lark postwar us; kerbachMissile_lark_stand postwar us; kerbachSight_lotfe7 ww2early de''',
    # the tank designer's parts: one set for every era, because the design says which it is
    ship='''
        kerbachShipDesign_hull ww1''',
    tank='''
        kerbachTankDesign_hull ww1; kerbachTankDesign_turret ww1; kerbachTankDesign_track ww1''',
    ammo='''
        kerbachAmmo_auto ww1;
        kerbachAmmo_303 ww1;            kerbachAmmo_50cal interwar;    kerbachAmmo_20mm interwar
        kerbachAmmo_23x152 ww2early ussr; kerbachAmmo_37x145 ww2early us; kerbachAmmo_30x90 ww2late
        kerbachAmmo_57mm ww2late;       kerbachAmmo_75mm ww2late;      kerbachAmmo_120mm postwar''',
    cockpit='''
        kerbachCockpit_spitfire ww2early uk; kerbachCockpit_yak9 ww2early ussr; kerbachCockpit_p40e ww2early us; kerbachCockpit_a6m2 ww2early jp; kerbachCockpit_f4f ww2early us
        kerbachCockpit_bf109g ww2early de;   kerbachCockpit_cr42 interwar it; kerbachCockpit_la5fn ww2late ussr
        kerbachCockpit_il2 ww2early ussr; kerbachCockpit_hurricane ww2early uk; kerbachCockpit_ju87 ww2early de; kerbachCockpit_he51 interwar de; kerbachCockpit_fury interwar uk
        kerbachCockpit_camel ww1 uk; kerbachCockpit_spad13 ww1 fr; kerbachCockpit_dr1 ww1 de
        kerbachCockpit_fw190 ww2late de; kerbachCockpit_f4u ww2late us; kerbachCockpit_typhoon ww2late uk; kerbachCockpit_sbd ww2early us; kerbachCockpit_p51 ww2late us
        kerbachCockpit_seafury ww2late uk; kerbachCockpit_beaufighter ww2late uk
        kerbachCockpit_bulldog interwar uk; kerbachCockpit_p12e interwar us; kerbachCockpit_hs123 ww2early de; kerbachCockpit_i16 ww2early ussr; kerbachCockpit_gladiator ww2early uk
        kerbachCockpit_albatros ww1 de; kerbachCockpit_dh4 ww1 us; kerbachCockpit_bristolf2b ww1 uk
        kerbachCockpit_me262 ww2late de; kerbachCockpit_p80 ww2late us; kerbachCockpit_meteor postwar uk; kerbachCockpit_p59 ww2late us; kerbachCockpit_me163 ww2late de
        kerbachCockpit_b25j ww2late us
        kerbachCockpit_he111 ww2early de
        kerbachCockpit_ju88 ww2early de
        kerbachCockpit_g4m ww2late jp
        kerbachCockpit_pe2 ww2early ussr
        kerbachCockpit_leo451 ww2early fr
        kerbachCockpit_lancaster ww2late uk
        kerbachCockpit_halifax ww2late uk
        kerbachCockpit_b24j ww2late us
        kerbachCockpit_b26 ww2early us
        kerbachCockpit_b17g ww2late us; kerbachCockpit_tu2 ww2early ussr; kerbachCockpit_mosquito ww2early uk
        kerbachCockpit_tb3 interwar ussr; kerbachCockpit_sm79 interwar it
        kerbachCockpit_f86d postwar us; kerbachCockpit_mig15 postwar ussr; kerbachCockpit_hunter postwar uk''',
    radar='''
        kerbachRadar_freya ww2early de;  kerbachRadar_redut ww2early ussr; kerbachRadar_scr270 ww2early us; kerbachRadar_chl ww2early uk
        kerbachRadar_sn2 ww2late de;     kerbachRadar_ai4 ww2early uk+us; kerbachRadar_gneis ww2late ussr
        kerbachRadar_scr720 ww2late us+uk; kerbachRadar_berlin ww2late de; kerbachRadar_wurzburg ww2early de; kerbachRadar_scr584 ww2late us
        kerbachRadar_izumrud postwar ussr; kerbachRadar_fansong postwar ussr; kerbachRadar_ai17 postwar uk; kerbachRadar_e4 postwar us''',
    # structure and the designers' option parts have no role word of their own: era only. A radar's extra aerials are for looks, so they have none either
    none='''
        kerbachRadar_ai4_rx ww2early uk+us
        kerbachOption_supercharger1 ww2early; kerbachOption_supercharger2 ww2late; kerbachOption_turbo1 ww2late; kerbachOption_turbo2 postwar; kerbachOption_coolingFlaps ww2early; kerbachOption_coolingFan ww2late; kerbachOption_radiatorChin interwar; kerbachOption_radiatorRing ww2late; kerbachOption_radiatorAway interwar; kerbachOption_propellerMiddle postwar; kerbachOption_contra postwar; kerbachOption_blades1 ww2early; kerbachOption_blades3 interwar; kerbachOption_blades4 ww2early; kerbachOption_blades5 ww2late; kerbachOption_blades6 postwar
        kerbachOption_gunFlashCone interwar; kerbachOption_gunBrake ww2late; kerbachOption_gunHeavyBarrel ww2early; kerbachOption_gunRoundsAP interwar; kerbachOption_gunRoundsAPI interwar; kerbachOption_gunRoundsMine ww2late
        kerbachOption_gunDome interwar; kerbachOption_gunBall ww2early; kerbachOption_gunElectric ww2early; kerbachOption_gunHydraulic interwar; kerbachOption_gunRemote ww2late; kerbachOption_gunAutoloader ww2late; kerbachOption_gunShipMount ww1; kerbachOption_gunShipLarge interwar
        kerbachShape_procedural_fuselage ww1; kerbachShape_procedural_cargo_bay ww2early; kerbachShape_procedural_rear_door ww2early; kerbachShape_procedural_bomb_bay interwar
        kerbachShape_procedural_wing ww1; kerbachShape_procedural_control ww1; kerbachShape_procedural_float ww1
        kerbachGear_procedural_fixed ww1; kerbachGear_procedural_retract interwar''',
).items() for name, era, country in ((*entry.split(), '')[:3] for entry in re.split(r'[;\n]', table) if entry.strip())}
for n, (e, c, r) in PARTS.items(): assert e in ERAS and set(c.split('+')) <= {*COUNTRIES, ''} and r in ROLES+['none'], n


# a second word beside ke_gun or ke_turret, which moves a gun from Tank guns or Turrets to a type of its own in the parts tab and in the gun mount window: part name: 'artillery' or 'antiair'
KINDS = {}
for n, k in KINDS.items(): assert k in ('artillery', 'antiair') and PARTS[n][2] in ('gun', 'turret'), n


def words(name):
    if name not in PARTS: raise SystemExit(f'{name} has no line in PARTS in strategy_tags.py: add its era, country and role there')
    era, country, role = PARTS[name]
    return ' '.join('ke_'+w for w in (era, *country.split('+'), role, KINDS.get(name)) if w and w != 'none')


def tagged(text):
    """The .cfg text with the fixed words at the end of every part's tags line."""
    out, name, inpart = [], None, False
    for line in text.split('\n'):
        if re.match(r'\s*PART\b', line): name, inpart = None, True
        key = re.match(r'\s*(\w+)\s*=\s*(.*?)\s*$', line)
        if inpart and key and key[1] == 'name' and not name: name = key[2]
        if inpart and key and key[1] == 'tags':
            line = re.sub(r'\s+ke_\w+', '', line.rstrip())+' '+words(name); inpart = False
        out.append(line)
    assert not inpart, f'{name} has no tags line'
    return engine_choices.member('\n'.join(out))                # the engine window's MODULE


if __name__ == '__main__':
    seen = []
    for f in sorted(f for d in sys.argv[1:] for f in glob.glob(d+'/**/*.cfg', recursive=True)):
        old = open(f, encoding='utf-8', newline='').read()
        if not re.search(r'(?m)^\s*PART\b', old): continue
        new = tagged(old)
        if new != old: open(f, 'w', encoding='utf-8', newline='').write(new); print('changed', os.path.relpath(f))
        seen += re.findall(r'(?m)^\s*PART\b[^{]*\{\s*(?://[^\n]*\s*)*name\s*=\s*(\S+)', new)
    print(len(set(seen)), 'parts,', len(PARTS), 'in PARTS; not found:', sorted(set(PARTS)-set(seen)) or 'none')
