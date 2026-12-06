// App de exemplo do SDK. O backend do cliente cria a sessão e entrega a captureUrl; aqui um relé local de ensaio
// (expo/ensaio/abrir.mjs) faz esse papel. A URL nunca aparece na tela nem no log (tem o token).
import { PpidCapturaProvider, type ResultadoCaptura, usePpidCaptura } from '@ppid-tecnologia/captura-expo';
import { StatusBar } from 'expo-status-bar';
import { useState } from 'react';
import { Button, ScrollView, StyleSheet, Switch, Text, TextInput, View } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';

export default function App() {
  return (
    <SafeAreaProvider>
      <PpidCapturaProvider>
        <Tela />
      </PpidCapturaProvider>
      <StatusBar style="auto" />
    </SafeAreaProvider>
  );
}

function Tela() {
  const { abrir } = usePpidCaptura();
  const [rele, setRele] = useState('http://127.0.0.1:8787');
  const [fecharNoFim, setFecharNoFim] = useState(true);
  const [linhas, setLinhas] = useState<string[]>([]);
  const anotar = (s: string) => setLinhas((l) => [...l.slice(-20), `${new Date().toISOString().slice(11, 19)} ${s}`]);

  async function buscarUrl(): Promise<string> {
    const resposta = await fetch(rele);
    return (await resposta.text()).trim();
  }

  async function iniciar(vezes: 1 | 2) {
    try {
      const url = await buscarUrl();
      const opcoes = {
        fecharNoFim,
        // SOMENTE ensaio local; app real não liga permitirHostLocal.
        permitirHostLocal: __DEV__,
        aoEvento: (e: unknown) => anotar(`evento ${JSON.stringify(e)}`),
      };
      const chamadas = [abrir(url, opcoes)];
      if (vezes === 2) chamadas.push(abrir(url, opcoes));
      const resultados = await Promise.allSettled(chamadas);
      for (const r of resultados) {
        anotar(r.status === 'fulfilled' ? `resultado ${descrever(r.value)}` : `recusada: ${String(r.reason)}`);
      }
    } catch (e) {
      anotar(`falha: ${String(e)}`);
    }
  }

  return (
    <SafeAreaView style={estilos.tela}>
      <ScrollView contentContainerStyle={estilos.conteudo}>
        <Text style={estilos.titulo}>Captura PPID embutida</Text>
        <Text>Relé de ensaio (expo/ensaio/abrir.mjs)</Text>
        <TextInput value={rele} onChangeText={setRele} autoCapitalize="none" style={estilos.campo} />
        <View style={estilos.linha}>
          <Text>Fechar sozinha no fim</Text>
          <Switch value={fecharNoFim} onValueChange={setFecharNoFim} />
        </View>
        <Button title="Abrir" onPress={() => iniciar(1)} />
        <Button title="Abrir duas vezes" onPress={() => iniciar(2)} />
        {linhas.map((l, i) => (
          // biome-ignore lint/suspicious/noArrayIndexKey: lista só cresce no fim
          <Text key={i}>{l}</Text>
        ))}
      </ScrollView>
    </SafeAreaView>
  );
}

function descrever(r: ResultadoCaptura): string {
  if (r.tipo === 'encerrada') return `encerrada (${r.motivo ?? 'sem motivo'})`;
  if (r.tipo === 'erro') return `erro (${r.codigo ?? 'sem código'})`;
  return r.tipo;
}

const estilos = StyleSheet.create({
  tela: { flex: 1 },
  conteudo: { padding: 16, gap: 12 },
  titulo: { fontSize: 20, fontWeight: '600' },
  campo: { borderWidth: 1, borderRadius: 6, padding: 8 },
  linha: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
});
