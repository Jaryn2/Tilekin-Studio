"""Build UPM and Custom Package archives for both Unity 6 targets."""
import io, json, os, pathlib, re, shutil, tarfile, tempfile, time, uuid

P = pathlib.Path
base = P(__file__).resolve().parent


def prepare(root, target):
    shutil.copytree(base / 'package', root, ignore=shutil.ignore_patterns('.*'))
    if target == '6000.7':
        manifest_path = root / 'package.json'
        manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
        manifest['unity'] = target
        manifest['dependencies']['com.unity.2d.tilemap.extras'] = '10.0.2'
        manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
        for path in root.rglob('*.md'):
            content = path.read_text(encoding='utf-8')
            # Keep the upgrade directions that mention both versions.
            before, sep, after = content.partition('## Update an existing project')
            before = before.replace('6000.3.31f1', '6000.7.1f1').replace('6000.3', target)
            before = before.replace('6.0.3', '10.0.2').replace('tilemap.extras@6.0/', 'tilemap.extras@10.0/')
            path.write_text(before + sep + after, encoding='utf-8')


def build(target):
    root = P('package')
    prepare(root, target)
    out = base / 'dist' / target
    out.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((root / 'package.json').read_text(encoding='utf-8'))
    assert manifest['unity'] == target
    manager = (root / 'Editor/VersionManager.cs').read_text(encoding='utf-8')
    assert f'const string AssetVersion = "{manifest["version"]}";' in manager, 'Sync Version Manager for Assets installs'
    stem = manifest['version'] + '-' + target
    tarball = out / (manifest['name'] + '-' + stem + '.tgz')
    unity = out / ('Tilekin-' + stem + '.unitypackage')
    def guid(name):
        return uuid.uuid5(uuid.NAMESPACE_URL,'com.tilekin.pixel-tileset-maker/'+name).hex
    def meta(name,is_folder):
        data='fileFormatVersion: 2\nguid: '+guid(name)+'\n'
        if is_folder:data+='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
        elif name.endswith('.cs'):data+='MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'
        elif name.endswith('.asmdef'):data+='AssemblyDefinitionImporter:\n  externalObjects: {}\n'
        elif name.endswith('.png'):data+='TextureImporter:\n  externalObjects: {}\n  mipmaps:\n    enableMipMap: 0\n  textureSettings:\n    filterMode: 0\n  spriteMode: 1\n  spritePixelsToUnits: 16\n  textureType: 8\n'
        elif name=='package.json':data+='PackageManifestImporter:\n  externalObjects: {}\n'
        else:data+='TextScriptImporter:\n  externalObjects: {}\n'
        return (data+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n').encode()
    for f in sorted(root.rglob('*')):
        if '~' not in str(f) and f.suffix!='.meta':
            P(str(f)+'.meta').write_bytes(meta(f.relative_to(root).as_posix(),f.is_dir()))
    # Unity preserves tar timestamps when importing a custom package.
    # Reusing epoch zero can leave Bee compiling against the previous DLL.
    stamp = int(time.time())
    def put(ar,name,data=None):
        ti=tarfile.TarInfo(name)
        ti.mtime=stamp
        ti.mode=0o644 if data!=None else 0o755
        if data==None:ti.type=tarfile.DIRTYPE
        ti.size=len(data or b'')
        ar.addfile(ti,io.BytesIO(data or b''))
    def add_asset(ar,name,data=None):
        id=guid(name);put(ar,id+'/')
        put(ar,id+'/pathname',('Assets/Tilekin'+('/'+name if name else '')).encode())
        put(ar,id+'/asset.meta',meta(name,data==None))
        if data!=None:put(ar,id+'/asset',data)
    with tarfile.open(tarball,'w:gz',format=tarfile.USTAR_FORMAT) as upm,tarfile.open(unity,'w:gz',format=tarfile.USTAR_FORMAT) as standard:
        add_asset(standard,'')
        for f in sorted(root.rglob('*')):
            if f.name.startswith('.'):continue
            name=f.relative_to(root).as_posix()
            data=f.read_bytes() if f.is_file() else None
            if f.is_file():put(upm,f.as_posix(),data)
            if f.suffix=='.meta' or name=='package.json':continue
            add_asset(standard,name.replace('Documentation~','Documentation').replace('Samples~','Samples'),data.replace(b'Documentation~/',b'Documentation/') if name=='README.md' else data)
    with tarfile.open(tarball) as u, tarfile.open(unity) as t:
        assert all(item.mtime > 0 for ar in (u,t) for item in ar if item.isfile())
        files=u.getnames()
        assert json.load(u.extractfile('package/package.json'))==manifest
        assert all(f.startswith('package/') and '..' not in f and u.extractfile(f).read()==P(f).read_bytes() for f in files)
        for file in files:
            if not file.endswith('.meta') and '~' not in file: assert file+'.meta' in files
        paths={}
        for m in t.getmembers():
            if m.isdir():
                id=m.name.strip('/')
                assert re.fullmatch('[0-9a-f]{32}',id) and id not in paths
                paths[id]=t.extractfile(id+'/pathname').read().decode()
                assert ('guid: '+id) in t.extractfile(id+'/asset.meta').read().decode()
        assert len(paths)==len(set(paths.values()))
        for sample in manifest['samples']:
            folder = sample['path']
            for filename in ('Source.png', 'Grassland.json', 'Star meadow design.json', 'Woodcut.json', 'Start.md'):
                key = guid(folder.replace('Samples~','Samples')+'/'+filename)
                assert t.extractfile(key+'/asset').read() == u.extractfile('package/'+folder+'/'+filename).read()
        manual = 'package/Documentation~/StartHere.html'
        assert manual in files
        key = guid('Documentation/StartHere.html')
        assert paths[key] == 'Assets/Tilekin/Documentation/StartHere.html'
        assert t.extractfile(key+'/asset').read() == u.extractfile(manual).read()
        for f in (f for f in files if f.endswith(('.cs','.asmdef'))):
            id=guid(f[len('package/'):])
            assert paths[id]=='Assets/Tilekin/'+f[len('package/'):]
            assert t.extractfile(id+'/asset').read()==u.extractfile(f).read()
            assert t.extractfile(id+'/asset.meta').read()==u.extractfile(f+'.meta').read()
        print('Validated both archives.',len(paths),'legacy assets and folders.',len(files),'package files.')


if __name__ == '__main__':
    for editor in ('6000.3', '6000.7'):
        with tempfile.TemporaryDirectory() as scratch:
            previous = P.cwd()
            try:
                os.chdir(scratch)
                build(editor)
            finally:
                os.chdir(previous)
