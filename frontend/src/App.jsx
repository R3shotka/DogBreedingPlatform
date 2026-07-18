import { useState, useEffect } from 'react'
import Header from './components/Header'
import LitterList from './components/LitterList'
import FeedbackBar from './components/FeedbackBar'

const BREEDER_ID_KEY = 'dogBreedingPlatform.breederId'

function App() {
  const [breederId, setBreederId] = useState(
    () => localStorage.getItem(BREEDER_ID_KEY) || ''
  )
  const [feedback, setFeedback] = useState(null)

  useEffect(() => {
    localStorage.setItem(BREEDER_ID_KEY, breederId)
  }, [breederId])

  return (
    <div>
      <Header breederId={breederId} onBreederIdChange={setBreederId} />
      <FeedbackBar feedback={feedback} onClear={() => setFeedback(null)} />
      <LitterList breederId={breederId} onFeedback={setFeedback} />
    </div>
  )
}

export default App