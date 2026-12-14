import { useCallback, useEffect, useState } from 'react';
import { FlatList, Platform, Pressable, StyleSheet, Text, View } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';

// El emulador de Android llega al localhost del PC por 10.0.2.2.
const API = Platform.OS === 'android' ? 'http://10.0.2.2:5080' : 'http://localhost:5080';

type Score = { player: string; car: string; score: number; damage: number };

export default function App() {
  const [scores, setScores] = useState<Score[]>([]);
  const [status, setStatus] = useState('Cargando…');

  const load = useCallback(async () => {
    setStatus('Cargando…');
    try {
      const response = await fetch(`${API}/leaderboard`);
      if (!response.ok) {
        throw new Error(`HTTP ${response.status}`);
      }
      const data: Score[] = await response.json();
      setScores(data);
      setStatus(data.length ? '' : 'Aún no hay puntajes.');
    } catch {
      setStatus('No se pudo conectar con la API.');
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  return (
    <SafeAreaProvider>
      <SafeAreaView style={styles.container}>
        <Text style={styles.title}>Juego de choques</Text>
        {status ? <Text style={styles.text}>{status}</Text> : null}
        <FlatList
          data={scores}
          keyExtractor={(_, i) => String(i)}
          renderItem={({ item, index }) => (
            <View style={styles.row}>
              <Text style={styles.text}>{index + 1}. {item.player} · {item.car}</Text>
              <Text style={styles.text}>{item.score}</Text>
            </View>
          )}
        />
        <Pressable style={styles.button} onPress={load}>
          <Text style={styles.buttonText}>Actualizar ranking</Text>
        </Pressable>
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, padding: 20, backgroundColor: '#101418' },
  title: { color: '#fff', fontSize: 28, fontWeight: 'bold', marginBottom: 16 },
  text: { color: '#fff', fontSize: 16 },
  row: { flexDirection: 'row', justifyContent: 'space-between', paddingVertical: 8 },
  button: { backgroundColor: '#2563eb', borderRadius: 8, padding: 14, alignItems: 'center' },
  buttonText: { color: '#fff', fontSize: 16, fontWeight: 'bold' },
});
