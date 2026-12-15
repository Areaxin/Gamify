import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs'
import { join, resolve } from 'node:path'
import process from 'node:process'
import { describe, expect, it } from 'vitest'

const frontend = resolve(process.cwd())
const root = resolve(frontend, '..')
const packageJson = JSON.parse(readFileSync(join(frontend, 'package.json'), 'utf8'))

function files(directory, extensions) {
  return readdirSync(directory).flatMap(name => {
    const path = join(directory, name)
    if (['node_modules', 'dist', 'bin', 'obj', '.git', 'tests'].includes(name)) return []
    if (statSync(path).isDirectory()) return files(path, extensions)
    return extensions.some(extension => name.endsWith(extension)) ? [path] : []
  })
}

describe('TC-006 kliento technologijos', () => {
  it('TC-006 kliento dalis naudoja React ir Vite', () => {
    expect(packageJson.dependencies.react).toBeDefined()
    expect(packageJson.dependencies['react-dom']).toBeDefined()
    expect(packageJson.devDependencies.vite).toBeDefined()
    expect(packageJson.scripts.dev).toBe('vite')
    expect(packageJson.scripts.build).toBe('vite build')
    expect(readFileSync(join(frontend, 'vite.config.js'), 'utf8')).toContain('@vitejs/plugin-react')
  })
})

describe('TC-023 slaptų duomenų saugojimas', () => {
  it('TC-023 kliento kode nėra OpenAI rakto ir jis neskaitomas iš aplinkos', () => {
    const source = files(join(frontend, 'src'), ['.js', '.jsx']).map(path => readFileSync(path, 'utf8')).join('\n')
    expect(source).not.toMatch(/sk-[A-Za-z0-9_-]{20,}/)
    expect(source).not.toContain('OPENAI')
  })

  it('TC-023 repozitorijoje nėra įrašytų API raktų', () => {
    const source = files(root, ['.js', '.jsx', '.cs', '.json', '.md', '.example'])
      .map(path => readFileSync(path, 'utf8')).join('\n')
    expect(source).not.toMatch(/sk-(proj-)?[A-Za-z0-9_-]{20,}/)
  })

  it('TC-023 .env failai neįtraukiami į versijų valdymą, o pavyzdyje raktas tuščias', () => {
    const gitignore = readFileSync(join(root, '.gitignore'), 'utf8').split(/\r?\n/)
    expect(gitignore).toContain('.env')
    expect(readFileSync(join(root, 'backend/Gamify.Api/.env.example'), 'utf8')).toMatch(/^OPENAI_API_KEY=\s*$/m)
  })
})

describe('TC-025 trečiųjų šalių bibliotekų licencijos', () => {
  const allowed = ['MIT', 'ISC', 'Apache-2.0', 'BSD-2-Clause', 'BSD-3-Clause', 'OFL-1.1']
  const dependencies = Object.keys({ ...packageJson.dependencies, ...packageJson.devDependencies })

  it.each(dependencies)('TC-025 %s licencija identifikuota ir leidžiama', name => {
    const path = join(frontend, 'node_modules', name, 'package.json')
    expect(existsSync(path)).toBe(true)
    const license = JSON.parse(readFileSync(path, 'utf8')).license
    expect(typeof license).toBe('string')
    expect(license.replace(/[()]/g, '').split(/ OR | AND /).some(item => allowed.includes(item.trim()))).toBe(true)
  })
})
